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
                if (internalLayerHandle.Layer.TryResolveBindingDataForType(typeof(T), out var ids))
                {
                    var bindingData = _diContainer.Maps[ids.map][ids.binding];
                    var pointer = new BindingPointer(ids.binding, ids.map, internalLayerHandle.Id);
                    IInjectionInstanceHandle<T> handle = new SingleValueHandle<T>(ReleaseInstance, bindingData.BindType, bindingData.GetInstance, pointer);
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
