using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Resolvers
{
    internal class ObjectResolver
    {
        private readonly DiContainer _diContainer;

        private readonly Dictionary<object, IInjectedObjectHandle> _injectedObjectHandles = new(ReferenceEqualityComparer.Instance);

        //Deferred injections still waiting for their bindings, moved to _injectedObjectHandles once injected
        private readonly Dictionary<object, DeferredInjectionHandle> _pendingInjections = new(ReferenceEqualityComparer.Instance);

        private readonly Dictionary<Type, TypeInjectionInfo> _typeInfoCache = new(); //Per type reflection data (injectable fields + cyclic dependency result)

        internal IReadOnlyDictionary<object, IInjectedObjectHandle> InjectedObjectHandles => _injectedObjectHandles;
        internal IReadOnlyDictionary<object, DeferredInjectionHandle> PendingInjections => _pendingInjections;
        public ObjectResolver(DiContainer diContainer) => _diContainer = diContainer;

        internal IInjectedObjectHandle Resolve<T>(T target, IInjectionLayerHandle layerHandle) where T : class
        {
            if (layerHandle == null) throw new ArgumentNullException(nameof(layerHandle));
            if (target == null) throw new ArgumentNullException(nameof(target));

            lock (_diContainer.SyncLock)
            {
                if (_injectedObjectHandles.TryGetValue(target, out var handle))
                {
                    if (handle is IInternalInjectedObjectHandle internalHandle && internalHandle.LayerHandle != layerHandle)
                        throw new AlreadyInjectedException();

                    UnityEngine.Debug.LogWarning($"Already injected object {target.GetType().FullName} with hash {target.GetHashCode()}");
                    return handle;
                }

                if (_pendingInjections.TryGetValue(target, out var pending))
                {
                    if (((IInternalInjectedObjectHandle)pending).LayerHandle != layerHandle) throw new AlreadyInjectedException();

                    //Any map registration that could complete the injection already has, so this throws the InjectionFailedException naming the missing fields
                    _ = ResolveBindingsForObject(target, layerHandle);
                    throw new InvalidOperationException($"The pending injection of {target.GetType().FullName} can be resolved, but was not completed by a map registration");
                }

                var fieldHandles = ResolveFieldHandlesForObject(target, layerHandle);
                handle = new InjectedObjectHandle(layerHandle, ReleaseInjectedObject, target, fieldHandles);
                _injectedObjectHandles.Add(target, handle);

                return handle;
            }
        }

        public IInjectedObjectHandle DeferInjection<T>(T target, IInjectionLayerHandle layerHandle, Action callback, Action<Exception> onFailed) where T : class
        {
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            if (layerHandle == null) throw new ArgumentNullException(nameof(layerHandle));
            if (target == null) throw new ArgumentNullException(nameof(target));

            IInjectedObjectHandle handle;
            var injectedImmediately = false;

            lock (_diContainer.SyncLock)
            {
                if (_pendingInjections.TryGetValue(target, out var pending))
                {
                    //Not injected yet, so the callback of this call is not invoked either
                    if (((IInternalInjectedObjectHandle)pending).LayerHandle != layerHandle) throw new AlreadyInjectedException();
                    return pending;
                }

                try
                {
                    handle = Resolve(target, layerHandle);
                    injectedImmediately = true;
                }
                catch (InjectionFailedException)
                {
                    var info = _typeInfoCache[target.GetType()];

                    var deferredHandle = new DeferredInjectionHandle(this, layerHandle, ReleaseDeferredHandle, target, null, callback, onFailed);
                    deferredHandle.RequiredTypes.AddRange(info.InjectableFields.Select(x => x.FieldType));

                    if (layerHandle is not IInternalInjectionLayerHandle internalLayerHandle) throw new InvalidOperationException();
                    var layer = internalLayerHandle.Layer;
                    layer.AddDeferredInjectionHandle(deferredHandle);

                    handle = deferredHandle;
                    _pendingInjections.Add(target, deferredHandle);
                }
            }

            //Outside the lock and the try, an exception from the callback must not be mistaken for a failed injection.
            //It is reported instead of thrown, so the caller always gets the handle of the injection that did happen.
            if (injectedImmediately)
                try
                {
                    callback();
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }

            return handle;
        }

        /// <summary>Moves a deferred injection that has just been injected from the pending injections to the injected objects. Called under the container lock.</summary>
        internal void CompletePendingInjection(DeferredInjectionHandle handle)
        {
            var target = ((IInternalInjectedObjectHandle)handle).Target;
            _pendingInjections.Remove(target);
            _injectedObjectHandles.Add(target, handle);
        }

        internal IReadOnlyList<IInjectedFieldHandle> ResolveFieldHandlesForObject(object target, IInjectionLayerHandle layerHandle)
        {
            lock (_diContainer.SyncLock)
            {
                var bindings = ResolveBindingsForObject(target, layerHandle);
                var internalLayerHandle = (IInternalInjectionLayerHandle)layerHandle;

                List<IInjectedFieldHandle> fieldHandles = new();
                try
                {
                    foreach (var (fieldInfo, ids) in bindings)
                    {
                        var map = _diContainer.Maps[ids.map];
                        var bindingData = map[ids.binding];

                        var pointer = new BindingPointer(ids.binding, ids.map, internalLayerHandle.Layer.Id);

                        fieldInfo.SetValue(target, bindingData.GetInstance(internalLayerHandle.Id));
                        IInjectedFieldHandle fieldHandle = new InjectedFieldHandle(pointer, fieldInfo, target, bindingData.BindType, ReleaseField);
                        var internalHandle = (IInternalInjectionHandle)fieldHandle;

                        map.InjectedFieldHandles.Add(internalHandle.Id, fieldHandle);
                        fieldHandles.Add(fieldHandle);
                    }
                }
                catch (Exception e)
                {
                    //A binding failed to create its instance (a throwing factory or constructor), release the fields that were already set so the target is left untouched
                    var releaseExceptions = ReleaseFieldHandles(fieldHandles);
                    if (releaseExceptions == null) throw;

                    releaseExceptions.Insert(0, e);
                    throw new AggregateException(releaseExceptions);
                }

                return fieldHandles;
            }
        }

        /// <summary>
        /// Validates the target and looks up the binding of every <c>[Inject]</c> field, without creating or setting anything.
        /// Throws the <see cref="InjectionFailedException"/> naming every field that cannot be resolved.
        /// </summary>
        private (FieldInfo field, (Guid map, Guid binding) ids)[] ResolveBindingsForObject(object target, IInjectionLayerHandle layerHandle)
        {
            if (!target.GetType().IsClass) throw new InvalidInjectionTargetException($"Cannot inject non-class type {target.GetType().FullName}");
            ExtinguishedHandleException.ThrowIfExtinguished(layerHandle);

            lock (_diContainer.SyncLock)
            {
                var targetType = target.GetType();

                var typeInfo = GetTypeInfo(targetType);
                if (typeInfo.HasCyclicDependency) throw new CyclicDependencyException(targetType);

                if (layerHandle is not IInternalInjectionLayerHandle internalLayerHandle) throw new InvalidOperationException();

                var injectableFields = typeInfo.InjectableFields;
                if (injectableFields.Length == 0) throw new InvalidInjectionTargetException($"No injectable fields on target {targetType.FullName}");

                var layer = internalLayerHandle.Layer;

                //An interface or abstract field only shows its fields through the type this layer binds to it, the layer caches the result
                if (typeInfo.DependsOnAbstractType &&
                    layer.HasCyclicDependencyThroughBindings(targetType, type => CyclicDependencyChecker.HasCyclicDependency(type, fieldType => GetBoundType(layer, fieldType))))
                    throw new CyclicDependencyException(targetType);

                //Look up the binding of every field and collect the ones that cannot be resolved
                var exceptions = new List<ResolveFailedException>();
                var bindings = new (FieldInfo field, (Guid map, Guid binding) ids)[typeInfo.InjectableFields.Length];
                for (var i = 0; i < typeInfo.InjectableFields.Length; i++)
                {
                    var fieldInfo = injectableFields[i];
                    if (!layer.TryResolveBindingDataForType(fieldInfo.FieldType, out var ids)) exceptions.Add(new ResolveFailedException(fieldInfo));

                    bindings[i] = (fieldInfo, ids);
                }

                //failed to resolve all the types, so we throw and say injection failed
                if (exceptions.Count > 0) throw new InjectionFailedException(targetType, layer.LayerName, exceptions);

                return bindings;
            }
        }

        /// <summary>Releases the given field handles, the exceptions thrown while releasing are returned instead of thrown, <c>null</c> when there were none.</summary>
        private static List<Exception> ReleaseFieldHandles(List<IInjectedFieldHandle> fieldHandles)
        {
            List<Exception> exceptions = null;
            foreach (var fieldHandle in fieldHandles)
                try
                {
                    fieldHandle.Dispose();
                }
                catch (Exception e)
                {
                    exceptions ??= new List<Exception>();
                    exceptions.Add(e);
                }

            return exceptions;
        }

        /// <summary>The type of the binding <paramref name="layer"/> resolves <paramref name="type"/> to, <c>null</c> when it has none. Called under the container lock.</summary>
        private Type GetBoundType(InjectionLayer layer, Type type) =>
            layer.TryResolveBindingDataForType(type, out var ids) ? _diContainer.Maps[ids.map][ids.binding].InstanceType : null;

        private TypeInjectionInfo GetTypeInfo(Type type)
        {
            if (_typeInfoCache.TryGetValue(type, out var info)) return info;
            info = new TypeInjectionInfo(type);
            _typeInfoCache.Add(type, info);
            return info;
        }

        internal void ClearTypeCache()
        {
            lock (_diContainer.SyncLock)
            {
                _typeInfoCache.Clear();
            }
        }

        private void ReleaseDeferredHandle(DeferredInjectionHandle injectionHandle, IInjectionLayerHandle layerHandle)
        {
            lock (_diContainer.SyncLock)
            {
                if (layerHandle is not IInternalInjectionLayerHandle internalLayerHandle) throw new InvalidOperationException();
                var layer = internalLayerHandle.Layer;
                layer.RemoveDeferedHandle(injectionHandle);

                //Still pending, nothing has been injected that needs releasing
                if (_pendingInjections.Remove(((IInternalInjectedObjectHandle)injectionHandle).Target))
                {
                    injectionHandle.InternalDispose();
                    return;
                }

                ReleaseInjectedObject(injectionHandle);
            }
        }

        private void ReleaseField(IInjectedFieldHandle fieldHandle)
        {
            if (fieldHandle is not IInternalInjectionHandle internalHandle) return;
            var pointer = fieldHandle.BindingPointer;

            lock (_diContainer.SyncLock)
            {
                if (!_diContainer.Maps.TryGetValue(pointer.MapId, out var mapContext)) return;
                if (mapContext.IsDisposed) //Checking to see if the map is being disposed of. To avoid a double disposal and a very fun collection modified exception. Followed by a bleeding injection system
                {
                    var target = fieldHandle.Target;
                    try
                    {
                        if (fieldHandle is { BindingType: BindType.Transient, Instance: IDisposable disposableInstance })
                            disposableInstance.Dispose();
                    }
                    finally
                    {
                        fieldHandle.FieldInfo.SetValue(target, null);
                        internalHandle.InternalDispose();
                        ExtinguishWhenFullyReleased(target);
                    }

                    return;
                }

                if (!mapContext.InjectedFieldHandles.Remove(internalHandle.Id)) return;

                try
                {
                    if (fieldHandle is { BindingType: BindType.Transient, Instance: IDisposable disposableInstance })
                    {
                        disposableInstance.Dispose();
                    }
                    else if (fieldHandle is { BindingType: BindType.Pooled })
                    {
                        var binding = mapContext[pointer.BindingId];
                        if (binding is IFactoryBinding factoryBinding)
                            factoryBinding.ReturnPooledInstance(fieldHandle.Instance);
                    }
                }
                finally
                {
                    fieldHandle.FieldInfo.SetValue(fieldHandle.Target, null);
                    internalHandle.InternalDispose();
                }
            }
        }

        /// <summary>
        /// Extinguishes the object handle of <paramref name="target"/> once a released map has cleared the last of its fields.
        /// A target with fields from a map that is still registered keeps its handle. Called under the container lock.
        /// </summary>
        private void ExtinguishWhenFullyReleased(object target)
        {
            if (target == null || !_injectedObjectHandles.TryGetValue(target, out var objectHandle)) return;

            var internalObjectHandle = (IInternalInjectedObjectHandle)objectHandle;
            foreach (var fieldHandle in internalObjectHandle.FieldHandles ?? Array.Empty<IInjectedFieldHandle>())
                if (!fieldHandle.IsExtinguished)
                    return;

            _injectedObjectHandles.Remove(target);
            internalObjectHandle.InternalDispose();
        }

        private void ReleaseInjectedObject(IInjectedObjectHandle injectionHandle)
        {
            var internalHandle = (IInternalInjectedObjectHandle)injectionHandle;
            lock (_diContainer.SyncLock)
            {
                //Kept, a map released while the fields are released can extinguish the handle, which clears its Target
                var target = internalHandle.Target;
                if (!_injectedObjectHandles.ContainsKey(target)) return;

                List<Exception> caughtExceptions = null;
                try
                {
                    foreach (var fieldHandle in internalHandle.FieldHandles ?? Array.Empty<InjectedFieldHandle>())
                        try
                        {
                            fieldHandle.Dispose();
                        }
                        catch (Exception e)
                        {
                            caughtExceptions ??= new List<Exception>();
                            caughtExceptions.Add(e);
                        }

                    if (caughtExceptions != null)
                        if (caughtExceptions.Count == 1)
                            throw caughtExceptions[0];
                        else
                            throw new AggregateException(caughtExceptions);
                }
                finally
                {
                    _injectedObjectHandles.Remove(target);
                    internalHandle.InternalDispose();
                }
            }
        }

        public void Clear()
        {
            lock (_diContainer.SyncLock)
            {
                List<Exception> caughtExceptions = null;
                foreach (var objectHandle in _injectedObjectHandles.Values.Concat(_pendingInjections.Values).ToArray())
                    try
                    {
                        objectHandle.Dispose();
                    }
                    catch (Exception e)
                    {
                        caughtExceptions ??= new List<Exception>();
                        caughtExceptions.Add(e);
                    }

                if (caughtExceptions != null)
                    if (caughtExceptions.Count == 1)
                        throw caughtExceptions[0];
                    else
                        throw new AggregateException(caughtExceptions);
            }
        }
    }
}
