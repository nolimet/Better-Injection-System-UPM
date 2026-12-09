using System;
using System.Collections.Generic;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem
{
    public partial class DiContainer
    {
        private MapContext _currentContext;

        private int _mapRegistrationDepth; //Above 1 while a map registers other maps from its Construct
        private readonly List<DeferredInjectionHandle> _injectedDeferredHandles = new(); //Deferred injections completed by the current registration, waiting for their callback

        internal IInjectionMapHandle RegisterMap(IInjectionMap map, IInjectionLayerHandle layerHandle)
        {
            if (layerHandle == null) throw new ArgumentNullException(nameof(layerHandle));
            ExtinguishedHandleException.ThrowIfExtinguished(layerHandle);
            if (map == null) throw new ArgumentNullException(nameof(map));

            DeferredInjectionHandle[] callbacksToInvoke = null;
            try
            {
                lock (SyncLock)
                {
                    _mapRegistrationDepth++;
                    try
                    {
                        return RegisterMapLocked(map, layerHandle);
                    }
                    finally
                    {
                        //Only the outermost registration hands out the callbacks, a nested map is still part of its parent's registration
                        if (--_mapRegistrationDepth == 0 && _injectedDeferredHandles.Count > 0)
                        {
                            callbacksToInvoke = _injectedDeferredHandles.ToArray();
                            _injectedDeferredHandles.Clear();
                        }
                    }
                }
            }
            finally
            {
                //Outside the lock, so a callback can safely register maps, inject or dispose handles
                if (callbacksToInvoke != null)
                    foreach (var deferredHandle in callbacksToInvoke)
                        deferredHandle.InvokeCallback();
            }
        }

        private IInjectionMapHandle RegisterMapLocked(IInjectionMap map, IInjectionLayerHandle layerHandle)
        {
            IInjectionMapHandle handle = null;
            var bindContext = new MapContext(map, layerHandle);
            var previousContext = _currentContext; //In the case of nested maps. One map registration triggers the registration of another map.
            _currentContext = bindContext;

            List<Exception> caughtExceptions = null;

            try
            {
                map.Construct(this);
            }
            catch (Exception e)
            {
                caughtExceptions = new List<Exception> { e };
            }
            finally
            {
                _currentContext = previousContext;
            }

            if (caughtExceptions == null)
            {
                if (bindContext.Bindings.Count == 0)
                    caughtExceptions = new List<Exception>
                    {
                        new InvalidOperationException("Need at least one element in a map")
                    };
                else
                    foreach (var context in bindContext.Bindings.Values)
                    {
                        if (context.BindType == BindType.Undefined)
                        {
                            caughtExceptions ??= new List<Exception>();
                            caughtExceptions.Add(new InvalidBindingException($"Binding type is undefined for {context.InstanceType.Name}"));
                        }

                        if (context.InstanceType == null)
                        {
                            caughtExceptions ??= new List<Exception>();
                            caughtExceptions.Add(new InvalidBindingException($"Instance type cannot be null"));
                        }
                    }
            }

            if (caughtExceptions == null)
            {
                handle = new MapHandle(bindContext.MapId, ReleaseMap);
                bindContext.MapHandle = handle;
                Maps.Add(bindContext.MapId, bindContext);
                MarkChanged();
            }
            else
            {
                try
                {
                    map.Deconstruct();
                }
                catch (Exception e)
                {
                    caughtExceptions.Add(e);
                }
            }

            if (caughtExceptions == null)
                ((IInternalInjectionLayerHandle)layerHandle).Layer.AddMap(bindContext, _injectedDeferredHandles, Fallback == null ? null : FallbackCanResolve);
            else if (caughtExceptions.Count == 1)
                throw caughtExceptions[0];
            else
                throw new AggregateException(caughtExceptions);

            return handle;
        }

        private void ReleaseMap(IInjectionMapHandle mapHandle)
        {
            var internalMapHandle = (IInternalInjectionHandle)mapHandle;

            lock (SyncLock)
            {
                if (!Maps.TryGetValue(internalMapHandle.Id, out var bindingContext)) return;
                var layer = ((IInternalInjectionLayerHandle)bindingContext.LayerHandle).Layer;
                MarkChanged();

                layer.RemoveMap(internalMapHandle.Id);
                try
                {
                    bindingContext.Map.Deconstruct();
                }
                finally
                {
                    try
                    {
                        bindingContext.Dispose();
                    }
                    finally
                    {
                        //Also when disposing an instance threw, the map is gone either way
                        Maps.Remove(internalMapHandle.Id);
                        internalMapHandle.InternalDispose();
                    }
                }
            }
        }
    }
}
