using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Resolvers
{
    internal class InstanceResolver
    {
        private readonly DiContainer _diContainer;
        private readonly Dictionary<Guid, IInjectionInstanceHandle> _instanceHandles = new();

        internal InstanceResolver(DiContainer diContainer) => _diContainer = diContainer;

        internal IInjectionInstanceHandle<T> Resolve<T>(IInjectionLayerHandle layerHandle) where T : class
        {
            ExtinguishedHandleException.ThrowIfExtinguished(layerHandle);
            if (layerHandle is not IInternalInjectionLayerHandle internalLayerHandle) throw new InvalidOperationException();

            lock (_diContainer.SyncLock)
            {
                var layer = internalLayerHandle.Layer;
                if (_diContainer.ResolvesThroughFallback(layer, typeof(T)))
                {
                    //Lazy like any other handle, the fallback resolver is only asked for the instance by GetInstance
                    var pointer = new BindingPointer(Guid.Empty, Guid.Empty, internalLayerHandle.Id);
                    IInjectionInstanceHandle<T> handle = new SingleValueHandle<T>(ReleaseInstance, BindType.Fallback, _ => _diContainer.ResolveFromFallback(layer, typeof(T)), pointer);
                    _diContainer.MarkChanged();
                    var internalHandle = (IInternalInjectionHandle)handle;
                    _instanceHandles[internalHandle.Id] = handle;
                    _diContainer.Fallback.InstanceHandles.Add(internalHandle.Id, handle);

                    return handle;
                }

                if (layer.TryResolveBindingDataForType(typeof(T), out var ids))
                {
                    var bindingData = _diContainer.Maps[ids.map][ids.binding];
                    var pointer = new BindingPointer(ids.binding, ids.map, internalLayerHandle.Id);
                    //Creating the instance can change what the binding holds (a singleton, cached or pooled instance), which the inspector shows
                    IInjectionInstanceHandle<T> handle = new SingleValueHandle<T>(ReleaseInstance, bindingData.BindType, layerId =>
                    {
                        var instance = bindingData.GetInstance(layerId);
                        _diContainer.MarkChanged();
                        return instance;
                    }, pointer);
                    _diContainer.MarkChanged();
                    var internalHandle = (IInternalInjectionHandle)handle;
                    _instanceHandles[internalHandle.Id] = handle;
                    _diContainer.Maps[ids.map].InstanceHandles.Add(internalHandle.Id, handle);

                    return handle;
                }
            }

            throw new ResolveFailedException(typeof(T));
        }

        private void ReleaseInstance(IInjectionInstanceHandle handle)
        {
            if (handle is not IInternalInjectionInstanceHandle internalHandle) return;

            lock (_diContainer.SyncLock)
            {
                _diContainer.MarkChanged();
                if (internalHandle.BindingType == BindType.Fallback)
                {
                    ReleaseFallbackInstance(internalHandle);
                    return;
                }

                var pointer = internalHandle.BindingPointer;
                var map = _diContainer.Maps[pointer.MapId];

                if (!_instanceHandles.TryGetValue(internalHandle.Id, out _)) return;
                if (map.IsDisposed) //Checking to see if the map is being disposed of. To avoid a double disposal and a very fun collection modified exception. Followed by a bleeding injection system
                {
                    try
                    {
                        //Only the instances a handle owns. Singletons and cached instances belong to their binding, which disposes them once when the map is released
                        if (internalHandle is { BindingType: BindType.Transient or BindType.Pooled, Instance: IDisposable disposable })
                            disposable.Dispose();
                    }
                    finally
                    {
                        internalHandle.InternalDispose();
                        _instanceHandles.Remove(internalHandle.Id);
                    }

                    return;
                }

                if (!map.InstanceHandles.Remove(internalHandle.Id)) return;

                try
                {
                    if (internalHandle is { BindingType: BindType.Transient, Instance: IDisposable disposableInstance })
                    {
                        disposableInstance.Dispose();
                    }
                    else if (internalHandle is { BindingType: BindType.Pooled })
                    {
                        var binding = map[pointer.BindingId];
                        if (binding is IFactoryBinding factoryBinding)
                            factoryBinding.ReturnPooledInstance(internalHandle.Instance);
                    }
                }
                finally
                {
                    internalHandle.InternalDispose();
                    _instanceHandles.Remove(internalHandle.Id);
                }
            }
        }

        /// <summary>Hands the instance of a handle resolved through the fallback resolver back to it, when it was resolved at all. Called under the container lock.</summary>
        private void ReleaseFallbackInstance(IInternalInjectionInstanceHandle internalHandle)
        {
            if (!_instanceHandles.Remove(internalHandle.Id)) return;

            var fallback = _diContainer.Fallback;
            var instance = internalHandle.Instance;
            try
            {
                if (fallback != null && fallback.InstanceHandles.Remove(internalHandle.Id) && instance != null)
                    fallback.Resolver.Release(internalHandle.RequestedType, instance);
            }
            finally
            {
                internalHandle.InternalDispose();
            }
        }

        /// <summary>The fallback resolver released the instance of this handle itself: the handle is extinguished without handing the instance back. Called under the container lock.</summary>
        internal void ForceReleaseFallbackInstance(IInjectionInstanceHandle handle)
        {
            var internalHandle = (IInternalInjectionInstanceHandle)handle;
            _diContainer.MarkChanged();
            _diContainer.Fallback.InstanceHandles.Remove(internalHandle.Id);
            _instanceHandles.Remove(internalHandle.Id);
            internalHandle.InternalDispose();
        }

        public void Clear()
        {
            lock (_diContainer.SyncLock)
            {
                List<Exception> caughtExceptions = null;

                foreach (var instanceHandle in _instanceHandles.Values.ToArray())
                    try
                    {
                        instanceHandle.Dispose();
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
