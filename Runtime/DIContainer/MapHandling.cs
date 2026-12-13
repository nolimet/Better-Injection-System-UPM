using System;
using System.Collections.Generic;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem
{
    public partial class DiContainer
    {
        private MapContext _currentContext;

        private int _mapRegistrationDepth; //Above 1 while a map registers other maps from its Construct
        private readonly List<DeferredInjectionHandle> _injectedDeferredHandles = new(); //Deferred injections completed by the current registration, waiting for their callback
        private readonly List<IInjectionMap> _mapsInConstruction = new(); //The maps whose Construct is running, outermost first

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
            ThrowIfAlreadyRegistered(map);

            IInjectionMapHandle handle = null;
            var bindContext = new MapContext(map, layerHandle);
            var previousContext = _currentContext; //In the case of nested maps. One map registration triggers the registration of another map.
            _currentContext = bindContext;
            _mapsInConstruction.Add(map);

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
                _mapsInConstruction.RemoveAt(_mapsInConstruction.Count - 1);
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
            {
                var layer = ((IInternalInjectionLayerHandle)layerHandle).Layer;
                WarnAboutSameLayerDuplicates(bindContext, layer);
                layer.AddMap(bindContext, _injectedDeferredHandles, Fallback == null ? null : FallbackCanResolve);
            }
            else if (caughtExceptions.Count == 1)
                throw caughtExceptions[0];
            else
                throw new AggregateException(caughtExceptions);

            return handle;
        }

        /// <summary>
        /// Throws when <paramref name="map"/> is already registered or its <c>Construct</c> is running: the same instance would be
        /// constructed twice and deconstructed by both handles. Checked before anything of the new registration happens.
        /// </summary>
        private void ThrowIfAlreadyRegistered(IInjectionMap map)
        {
            var mapName = map.GetType().GetDisplayName();

            foreach (var constructing in _mapsInConstruction)
                if (ReferenceEquals(constructing, map))
                    throw new MapAlreadyRegisteredException(map.GetType(),
                        $"Map {mapName} registers itself from its own Construct. One map instance can only be registered once at a time.");

            foreach (var context in Maps.Values)
                if (ReferenceEquals(context.Map, map))
                    throw new MapAlreadyRegisteredException(map.GetType(),
                        $"This instance of map {mapName} is already registered on layer '{GetLayerName(((IInternalInjectionLayerHandle)context.LayerHandle).Layer)}'. " +
                        "One map instance can only be registered once at a time: dispose its handle first, or register a new instance of the map.");
        }

        /// <summary>
        /// Logs a warning when <paramref name="context"/>, about to be added to <paramref name="layer"/>, is a map type the layer already has,
        /// and one listing every type it binds that the layer's own maps (or the map itself) already bind: the binding registered last
        /// silently wins. Overriding a parent layer's binding is what child layers are for, so only the layer's own maps count.
        /// </summary>
        private static void WarnAboutSameLayerDuplicates(MapContext context, InjectionLayer layer)
        {
            var mapType = context.Map.GetType();
            var layerName = GetLayerName(layer);

            foreach (var existing in layer.Maps)
                if (existing.Map.GetType() == mapType)
                {
                    UnityEngine.Debug.LogWarning($"Map {mapType.GetDisplayName()} is registered on layer '{layerName}' a second time, while the earlier registration " +
                                   "is still there. Its bindings replace the earlier ones of the same types. Dispose the earlier handle first, " +
                                   "or register the second map on a child layer when it is meant to override the first.");
                    break;
                }

            //Who binds each type on this layer so far, replayed in registration order like the layer's table
            var bound = new Dictionary<Type, (MapContext map, IBindData binding)>();
            foreach (var existing in layer.Maps)
                foreach (var binding in existing.Bindings.Values)
                    foreach (var type in BoundTypes(binding))
                        bound[type] = (existing, binding);

            List<string> overridden = null;
            var reported = new HashSet<Type>();
            foreach (var binding in context.Bindings.Values)
                foreach (var type in BoundTypes(binding))
                {
                    if (bound.TryGetValue(type, out var earlier) && IsWorthReporting(type, earlier.binding, binding) && reported.Add(type))
                        (overridden ??= new List<string>()).Add(
                            $"{type.GetDisplayName()} (bound by {(earlier.map == context ? "an earlier binding in the same map" : $"map {earlier.map.Map.GetType().GetDisplayName()}")})");

                    bound[type] = (context, binding);
                }

            if (overridden != null)
                UnityEngine.Debug.LogWarning($"Map {mapType.GetDisplayName()} on layer '{layerName}' binds types that are already bound on that layer: " +
                               $"{string.Join(", ", overridden)}. The binding registered last wins. Use Except<T>() to leave a type out of AsAll(), " +
                               "or a child layer to override a binding on purpose.");
            return;

            static IEnumerable<Type> BoundTypes(IBindData binding)
            {
                yield return binding.InstanceType;
                if (binding.Alias != null)
                    foreach (var alias in binding.Alias.Types)
                        yield return alias;
            }

            //A type both bindings only reach as an alias, from the .NET SDK or Unity (MonoBehaviour, Component...), is shared by
            //unrelated types and not a service anyone resolves. A type either binding binds directly is always reported.
            static bool IsWorthReporting(Type type, IBindData earlier, IBindData later) =>
                type == earlier.InstanceType || type == later.InstanceType || !type.IsFrameworkType();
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
