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

        private readonly Dictionary<object, IInjectedObjectHandle> _injectedObjectHandles = new(ObjectReferenceComparer.Instance);

        //Deferred injections still waiting for their bindings, moved to _injectedObjectHandles once injected
        private readonly Dictionary<object, DeferredInjectionHandle> _pendingInjections = new(ObjectReferenceComparer.Instance);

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
                _diContainer.MarkChanged();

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
                    _diContainer.MarkChanged();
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
            _diContainer.MarkChanged();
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
                    foreach (var (fieldInfo, legacyAttribute, ids, throughFallback) in bindings)
                    {
                        if (throughFallback)
                        {
                            fieldHandles.Add(InjectFromFallback(target, fieldInfo, legacyAttribute, internalLayerHandle.Layer));
                            continue;
                        }

                        var map = _diContainer.Maps[ids.map];
                        var bindingData = map[ids.binding];

                        var pointer = new BindingPointer(ids.binding, ids.map, internalLayerHandle.Layer.Id);

                        var instance = bindingData.GetInstance(internalLayerHandle.Id);
                        fieldInfo.SetValue(target, instance);
                        IInjectedFieldHandle fieldHandle = new InjectedFieldHandle(pointer, fieldInfo, target, instance, bindingData.BindType, legacyAttribute, ReleaseField);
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

                foreach (var (fieldInfo, legacyAttribute, _, _) in bindings)
                    if (legacyAttribute != null)
                        _diContainer.OnLegacyFieldInjected(fieldInfo, legacyAttribute);

                return fieldHandles;
            }
        }

        /// <summary>Sets <paramref name="fieldInfo"/> to an instance from the fallback resolver and tracks its handle on the fallback. Called under the container lock.</summary>
        private IInjectedFieldHandle InjectFromFallback(object target, FieldInfo fieldInfo, Type legacyAttribute, InjectionLayer layer)
        {
            var instance = _diContainer.ResolveFromFallback(layer, fieldInfo.FieldType);
            fieldInfo.SetValue(target, instance);

            var pointer = new BindingPointer(Guid.Empty, Guid.Empty, layer.Id);
            IInjectedFieldHandle fieldHandle = new InjectedFieldHandle(pointer, fieldInfo, target, instance, BindType.Fallback, legacyAttribute, ReleaseField);
            _diContainer.Fallback.InjectedFieldHandles.Add(((IInternalInjectionHandle)fieldHandle).Id, fieldHandle);
            return fieldHandle;
        }

        /// <summary>
        /// Validates the target and looks up the binding of every injectable field (<c>[Inject]</c> or a legacy attribute of the fallback resolver),
        /// without creating or setting anything. <c>legacyAttribute</c> is the legacy attribute that makes the field injectable, <c>null</c> for <c>[Inject]</c>.
        /// A field resolved through the fallback resolver has no binding ids, it is marked by <c>throughFallback</c> instead.
        /// Throws the <see cref="InjectionFailedException"/> naming every field that cannot be resolved.
        /// </summary>
        private (FieldInfo field, Type legacyAttribute, (Guid map, Guid binding) ids, bool throughFallback)[] ResolveBindingsForObject(object target, IInjectionLayerHandle layerHandle)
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
                    layer.HasCyclicDependencyThroughBindings(targetType,
                        type => CyclicDependencyChecker.HasCyclicDependency(type, fieldType => GetBoundType(layer, fieldType), CurrentInjectAttributes)))
                    throw new CyclicDependencyException(targetType);

                //Look up the binding of every field and collect the ones that cannot be resolved
                var exceptions = new List<ResolveFailedException>();
                var bindings = new (FieldInfo field, Type legacyAttribute, (Guid map, Guid binding) ids, bool throughFallback)[typeInfo.InjectableFields.Length];
                for (var i = 0; i < typeInfo.InjectableFields.Length; i++)
                {
                    var fieldInfo = injectableFields[i];
                    var legacyAttribute = typeInfo.LegacyAttributes[i];
                    if (_diContainer.ResolvesThroughFallback(layer, fieldInfo.FieldType))
                    {
                        bindings[i] = (fieldInfo, legacyAttribute, default, true);
                        continue;
                    }

                    if (!layer.TryResolveBindingDataForType(fieldInfo.FieldType, out var ids)) exceptions.Add(new ResolveFailedException(fieldInfo));

                    bindings[i] = (fieldInfo, legacyAttribute, ids, false);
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

        /// <summary>
        /// The type of the binding <paramref name="layer"/> resolves <paramref name="type"/> to, <c>null</c> when it has none.
        /// Also <c>null</c> when it resolves through the fallback resolver, whose instances are not followed by the cycle check. Called under the container lock.
        /// </summary>
        private Type GetBoundType(InjectionLayer layer, Type type) =>
            !_diContainer.ResolvesThroughFallback(layer, type) && layer.TryResolveBindingDataForType(type, out var ids) ? _diContainer.Maps[ids.map][ids.binding].InstanceType : null;

        /// <summary><c>[Inject]</c>, and the legacy attributes of the fallback resolver while one is registered. Called under the container lock.</summary>
        private InjectAttributeSet CurrentInjectAttributes => _diContainer.Fallback?.InjectAttributes ?? InjectAttributeSet.Default;

        private TypeInjectionInfo GetTypeInfo(Type type)
        {
            if (_typeInfoCache.TryGetValue(type, out var info)) return info;
            info = new TypeInjectionInfo(type, CurrentInjectAttributes);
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

        /// <summary>
        /// The attributes that mark a field to inject changed (a fallback resolver with legacy attributes was registered or unregistered):
        /// forgets the cached fields of every type and recomputes the types each pending deferred injection waits for. Called under the container lock.
        /// A pending target left without injectable fields gets no required types, so the next processing injects it, which fails and reports why.
        /// </summary>
        internal void OnInjectAttributesChanged()
        {
            _typeInfoCache.Clear();
            foreach (var pending in _pendingInjections.Values)
            {
                var target = ((IInternalInjectedObjectHandle)pending).Target;
                pending.RequiredTypes.Clear();
                pending.RequiredTypes.AddRange(GetTypeInfo(target.GetType()).InjectableFields.Select(x => x.FieldType));
            }
        }

        private void ReleaseDeferredHandle(DeferredInjectionHandle injectionHandle, IInjectionLayerHandle layerHandle)
        {
            lock (_diContainer.SyncLock)
            {
                if (layerHandle is not IInternalInjectionLayerHandle internalLayerHandle) throw new InvalidOperationException();
                var layer = internalLayerHandle.Layer;
                layer.RemoveDeferedHandle(injectionHandle);
                _diContainer.MarkChanged();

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
                _diContainer.MarkChanged();
                if (fieldHandle.BindingType == BindType.Fallback)
                {
                    ReleaseFallbackField(fieldHandle, internalHandle);
                    return;
                }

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
        /// Hands the instance of a field resolved through the fallback resolver back to it and clears the field.
        /// While the fallback resolver is being unregistered, the object handle is extinguished once all its fields are cleared, like for a released map. Called under the container lock.
        /// </summary>
        private void ReleaseFallbackField(IInjectedFieldHandle fieldHandle, IInternalInjectionHandle internalHandle)
        {
            var fallback = _diContainer.Fallback;
            if (fallback == null || !fallback.InjectedFieldHandles.Remove(internalHandle.Id)) return;

            var target = fieldHandle.Target;
            var instance = fieldHandle.Instance;
            try
            {
                if (instance != null) fallback.Resolver.Release(fieldHandle.FieldInfo.FieldType, instance);
            }
            finally
            {
                fieldHandle.FieldInfo.SetValue(target, null);
                internalHandle.InternalDispose();
                if (fallback.IsDisposed) ExtinguishWhenFullyReleased(target);
            }
        }

        /// <summary>
        /// The fallback resolver released the instance of this field itself: the field is cleared without handing the instance back,
        /// and the object handle is extinguished once all its fields are cleared, like for a released map. Called under the container lock.
        /// </summary>
        internal void ForceReleaseFallbackField(IInjectedFieldHandle fieldHandle)
        {
            var internalHandle = (IInternalInjectionHandle)fieldHandle;
            if (!_diContainer.Fallback.InjectedFieldHandles.Remove(internalHandle.Id)) return;

            var target = fieldHandle.Target;
            fieldHandle.FieldInfo.SetValue(target, null);
            internalHandle.InternalDispose();
            ExtinguishWhenFullyReleased(target);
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
                _diContainer.MarkChanged();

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
