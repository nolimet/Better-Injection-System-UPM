using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Data.Handles;

namespace BetterInjectionSystem.Data
{
    internal class InjectionLayer : IDisposable
    {
        public readonly Guid Id = Guid.NewGuid();
        public bool IsDisposed { get; private set; }
        /// <summary>The maps registered on this layer, in registration order.</summary>
        public IReadOnlyList<MapContext> Maps => _mapContexts;

        public readonly InjectionLayer Parent;
        public readonly HashSet<InjectionLayer> Children = new();
        public readonly string LayerName;

        //A list, not a dictionary: rebuilding the table replays the maps in registration order so the last registered binding keeps winning,
        //a dictionary reuses the slot of a removed entry and would put a later map before an earlier one
        private readonly List<MapContext> _mapContexts = new();
        private readonly Dictionary<Type, (Guid map, Guid binding)> _resolvedTypes = new();
        private readonly List<DeferredInjectionHandle> _deferredHandles = new();

        //The cycle check of target types with interface or abstract fields, which depends on the bindings of this layer.
        //Cleared whenever _resolvedTypes changes, the static part of the check is cached per type in TypeInjectionInfo.
        private readonly Dictionary<Type, bool> _bindingCycleResults = new();

        public InjectionLayer(InjectionLayer parent, string layerId) => (Parent, LayerName) = (parent, layerId);

        /// <summary>Every type this layer resolves, its own and its ancestors' bindings, with the map and binding that wins. Read-only, for diagnostics. Read under the container lock.</summary>
        public IReadOnlyDictionary<Type, (Guid map, Guid binding)> ResolvedTypeEntries => _resolvedTypes;

        /// <summary>The deferred injections on this layer still waiting for bindings. Read-only, for diagnostics. Read under the container lock.</summary>
        public IReadOnlyList<DeferredInjectionHandle> PendingDeferredHandles => _deferredHandles;

        public bool TryResolveBindingDataForType(Type type, out (Guid map, Guid binding) bindingIds)
        {
            if (_resolvedTypes.TryGetValue(type, out var ids))
            {
                bindingIds = ids;
                return true;
            }

            bindingIds = (Guid.Empty, Guid.Empty);
            return false;
        }

        public bool HasType(Type fieldInfoFieldType) => _resolvedTypes.ContainsKey(fieldInfoFieldType);

        /// <summary>
        /// Whether <paramref name="targetType"/> is cyclic through the bindings of this layer. <paramref name="check"/> only runs the
        /// first time for a type, the result is reused until the resolved types of this layer change. Called under the container lock.
        /// </summary>
        public bool HasCyclicDependencyThroughBindings(Type targetType, Func<Type, bool> check)
        {
            if (!_bindingCycleResults.TryGetValue(targetType, out var cyclic))
                _bindingCycleResults[targetType] = cyclic = check(targetType);

            return cyclic;
        }

        public void AddDeferredInjectionHandle(DeferredInjectionHandle handle)
        {
            _deferredHandles.Add(handle);
        }

        public void RemoveDeferedHandle(DeferredInjectionHandle injectionHandle)
        {
            _deferredHandles.Remove(injectionHandle);
        }

        /// <summary>
        /// Injects every deferred handle of this layer whose required types can all be resolved now.
        /// Only call this once the resolved types of the layer are complete, a half rebuilt layer could inject a parent binding that a child map overrides.
        /// A handle is removed from the pending list before it is injected, so a re-entrant call can never inject it twice.
        /// The callbacks are not invoked here, the processed handles are added to <paramref name="injectedHandles"/> so the caller can invoke them outside the lock.
        /// A handle whose injection failed is added as well, it reports its failure instead of invoking the callback.
        /// <paramref name="fallbackCanResolve"/> is asked for the types the layer cannot resolve itself, <c>null</c> when there is no fallback resolver.
        /// </summary>
        private void ProcessDeferredHandles(List<DeferredInjectionHandle> injectedHandles, Func<Type, bool> fallbackCanResolve)
        {
            var i = 0;
            while (i < _deferredHandles.Count)
            {
                var handle = _deferredHandles[i];
                if (!CanResolveAll(handle.RequiredTypes, fallbackCanResolve))
                {
                    i++;
                    continue;
                }

                _deferredHandles.RemoveAt(i);
                handle.Resolve(); //Never throws, a failure is kept on the handle and released, a throwing factory would most likely throw again on a retry
                injectedHandles.Add(handle);
            }
        }

        private bool CanResolveAll(List<Type> types, Func<Type, bool> fallbackCanResolve)
        {
            foreach (var type in types)
                if (!_resolvedTypes.ContainsKey(type) && (fallbackCanResolve == null || !fallbackCanResolve(type)))
                    return false;

            return true;
        }

        public void AddMap(MapContext context, List<DeferredInjectionHandle> injectedHandles, Func<Type, bool> fallbackCanResolve)
        {
            _mapContexts.Add(context);
            AddBindingsFromMapContext(context);
            UpdateChildrenRecursive(Children);

            //Only now every layer below this one knows the new bindings
            ProcessDeferredHandlesRecursive(injectedHandles, fallbackCanResolve);
            return;

            //A child rebuilds from the whole chain instead of copying the new bindings, a binding of a child layer has to keep overriding the one of a parent
            void UpdateChildrenRecursive(HashSet<InjectionLayer> children)
            {
                foreach (var child in children)
                {
                    child.RebuildResolvedTypes();
                    UpdateChildrenRecursive(child.Children);
                }
            }
        }

        /// <summary>Processes the deferred handles of this layer and all its descendants, see <see cref="ProcessDeferredHandles"/>.</summary>
        public void ProcessDeferredHandlesRecursive(List<DeferredInjectionHandle> injectedHandles, Func<Type, bool> fallbackCanResolve)
        {
            ProcessDeferredHandles(injectedHandles, fallbackCanResolve);
            foreach (var child in Children.ToArray()) child.ProcessDeferredHandlesRecursive(injectedHandles, fallbackCanResolve);
        }

        /// <summary>Clears the cached cycle checks of this layer and all its descendants, for when the way a type resolves changed outside the bindings.</summary>
        public void ClearBindingCycleResultsRecursive()
        {
            _bindingCycleResults.Clear();
            foreach (var child in Children) child.ClearBindingCycleResultsRecursive();
        }

        public void RemoveMap(Guid mapId)
        {
            _mapContexts.RemoveAll(context => context.MapId == mapId);
            RebuildResolvedTypes();
            UpdateChildrenRecursive(Children);
            return;

            void UpdateChildrenRecursive(HashSet<InjectionLayer> children)
            {
                foreach (var child in children)
                {
                    child.RebuildResolvedTypes();
                    UpdateChildrenRecursive(child.Children);
                }
            }
        }

        private void AddBindingsFromMapContext(MapContext context)
        {
            _bindingCycleResults.Clear();

            foreach (var binding in context.Bindings.Values)
            {
                _resolvedTypes[binding.InstanceType] = (context.MapId, binding.Id);
                if (binding.Alias != null)
                    foreach (var aliasType in binding.Alias.Types)
                        _resolvedTypes[aliasType] = (context.MapId, binding.Id);
            }
        }

        public void RebuildResolvedTypes()
        {
            _resolvedTypes.Clear();
            _bindingCycleResults.Clear();

            AggregateParentBindings(this);
            return;

            void AggregateParentBindings(InjectionLayer layer)
            {
                if (layer.Parent != null)
                    AggregateParentBindings(layer.Parent);

                foreach (var mapContext in layer._mapContexts) AddBindingsFromMapContext(mapContext);
            }
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;

            foreach (var childLayer in Children.ToArray()) childLayer.Dispose();
            foreach (var map in _mapContexts.ToArray()) map.MapHandle.Dispose();
            foreach (var injectionHandle in _deferredHandles.ToArray()) injectionHandle.Dispose();

            _mapContexts.Clear();
            _resolvedTypes.Clear();
            _bindingCycleResults.Clear();
            _deferredHandles.Clear();

            Children.Clear();
            Parent?.Children.Remove(this);
        }

        public bool CanResolve(Type type)
        {
            return _resolvedTypes.ContainsKey(type);
        }
    }
}
