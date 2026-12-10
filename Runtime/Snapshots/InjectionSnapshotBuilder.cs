using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.BindData;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Interfaces;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>
    /// Copies the state of a container into an <see cref="InjectionSnapshot"/>, under the container lock. Only reads: it never calls <c>GetRootLayer</c>,
    /// <c>GetInstance</c>, the fallback resolver or a member of an injected object (other than <see cref="object.GetType"/>).
    /// </summary>
    internal sealed class InjectionSnapshotBuilder
    {
        private readonly DiContainer _container;

        private readonly Dictionary<Guid, SnapshotLayer> _layers = new();
        private readonly Dictionary<Guid, SnapshotMap> _maps = new();
        private readonly Dictionary<Guid, SnapshotBinding> _bindings = new();
        private readonly Dictionary<int, SnapshotInstance> _instances = new();
        private readonly Dictionary<object, int> _instanceKeys = new(ObjectReferenceComparer.Instance);
        private readonly List<SnapshotInjectedTarget> _targets = new();
        private readonly List<SnapshotInstanceHandle> _instanceHandles = new();
        private readonly List<SnapshotDeferredInjection> _pending = new();

        public InjectionSnapshotBuilder([NotNull] DiContainer container) => _container = container;

        [NotNull]
        public InjectionSnapshot Build()
        {
            lock (_container.SyncLock)
            {
                var version = _container.Version;
                var root = _container.RootLayer;
                if (root != null) AddLayers(root);

                AddInjectedTargets();
                AddInstanceHandles();
                var fallback = CreateFallback();

                return new InjectionSnapshot(version, DateTime.UtcNow, root?.Id ?? Guid.Empty, _layers, _maps, _bindings, _instances, _targets, _instanceHandles, _pending, fallback);
            }
        }

        /// <summary>Adds the layers parents first, without recursion so a very deep tree cannot overflow the stack.</summary>
        private void AddLayers(InjectionLayer root)
        {
            var stack = new Stack<(InjectionLayer layer, int depth)>();
            stack.Push((root, 0));
            while (stack.Count > 0)
            {
                var (layer, depth) = stack.Pop();

                var mapIds = new List<Guid>();
                foreach (var map in layer.Maps)
                {
                    mapIds.Add(map.MapId);
                    AddMap(map, layer.Id);
                }

                var children = layer.Children.ToArray();
                var resolvedTypes = layer.ResolvedTypeEntries
                    .Select(entry => new SnapshotResolvedType(entry.Key, entry.Value.map, entry.Value.binding, GetOwnerLayerId(entry.Value.map)))
                    .OrderBy(entry => entry.Type.FullName, StringComparer.Ordinal)
                    .ToArray();

                _layers.Add(layer.Id, new SnapshotLayer(layer.Id, layer.LayerName, layer.Parent?.Id ?? Guid.Empty, depth, children.Select(x => x.Id).ToArray(), mapIds, resolvedTypes));

                foreach (var deferred in layer.PendingDeferredHandles) AddPending(deferred, layer);

                //Pushed in reverse so they are popped, and listed in the snapshot, in the order the layer has them
                for (var i = children.Length - 1; i >= 0; i--) stack.Push((children[i], depth + 1));
            }
        }

        private void AddMap(MapContext map, Guid layerId)
        {
            foreach (var binding in map.Bindings.Values)
            {
                var aliases = binding.Alias.Types.OrderBy(x => x.FullName, StringComparer.Ordinal).ToArray();
                var isInstanceBinding = binding.GetType().IsGenericType && binding.GetType().GetGenericTypeDefinition() == typeof(InstanceBindData<>);
                _bindings.Add(binding.Id, new SnapshotBinding(binding.Id, map.MapId, layerId, binding.BindType, binding.InstanceType, aliases, binding.Alias.AddedBaseType, isInstanceBinding, binding.GetInstanceState()));
            }

            _maps.Add(map.MapId, new SnapshotMap(map.MapId, map.Map.GetType(), layerId, map.Bindings.Keys.ToArray(), map.InjectedFieldHandles.Count, map.InstanceHandles.Count));
        }

        private void AddPending(DeferredInjectionHandle deferred, InjectionLayer layer)
        {
            var target = ((IInternalInjectedObjectHandle)deferred).Target;
            if (target == null) return;

            var fallbackTypes = _container.Fallback?.ResolvedTypes;
            var required = deferred.RequiredTypes.Distinct().ToArray();
            var missing = required.Where(type => !layer.CanResolve(type) && (fallbackTypes == null || !fallbackTypes.Contains(type))).ToArray();
            _pending.Add(new SnapshotDeferredInjection(target.GetType(), layer.Id, required, missing, new WeakReference(target)));
        }

        private void AddInjectedTargets()
        {
            foreach (var handle in _container.ObjectResolver.InjectedObjectHandles.Values)
            {
                if (handle is not IInternalInjectedObjectHandle internalHandle) continue;
                var target = internalHandle.Target;
                if (target == null) continue;

                var targetId = _targets.Count + 1;
                var layerId = GetLayerId(internalHandle.LayerHandle);
                var fields = new List<SnapshotInjectedField>();
                foreach (var fieldHandle in internalHandle.FieldHandles ?? Array.Empty<IInjectedFieldHandle>())
                {
                    if (fieldHandle.IsExtinguished) continue;

                    var pointer = fieldHandle.BindingPointer;
                    var fieldInfo = fieldHandle.FieldInfo;
                    var injectedKey = GetInstanceKey(fieldHandle.InjectedInstance);
                    var currentKey = GetInstanceKey(fieldHandle.Instance);
                    var ownerLayerId = fieldHandle.BindingType == BindType.Fallback ? Guid.Empty : GetOwnerLayerId(pointer.MapId);

                    fields.Add(new SnapshotInjectedField(targetId, fieldInfo.Name, fieldInfo.DeclaringType ?? target.GetType(), fieldInfo.FieldType, fieldHandle.BindingType,
                        pointer.MapId, pointer.BindingId, pointer.LayerId, ownerLayerId, injectedKey, currentKey, fieldHandle.LegacyAttribute));
                }

                _targets.Add(new SnapshotInjectedTarget(targetId, target.GetType(), layerId, handle is DeferredInjectionHandle, fields, new WeakReference(target)));
            }
        }

        private void AddInstanceHandles()
        {
            foreach (var map in _container.Maps.Values)
            foreach (var handle in map.InstanceHandles.Values)
                AddInstanceHandle(handle);

            if (_container.Fallback == null) return;
            foreach (var handle in _container.Fallback.InstanceHandles.Values) AddInstanceHandle(handle);
        }

        private void AddInstanceHandle(IInjectionInstanceHandle handle)
        {
            if (handle is not IInternalInjectionInstanceHandle internalHandle || handle.IsExtinguished) return;

            var pointer = internalHandle.BindingPointer;
            var ownerLayerId = internalHandle.BindingType == BindType.Fallback ? Guid.Empty : GetOwnerLayerId(pointer.MapId);
            _instanceHandles.Add(new SnapshotInstanceHandle(internalHandle.RequestedType, internalHandle.BindingType, pointer.MapId, pointer.BindingId, pointer.LayerId, ownerLayerId,
                GetInstanceKey(internalHandle.Instance)));
        }

        private SnapshotFallback CreateFallback()
        {
            var fallback = _container.Fallback;
            if (fallback == null) return SnapshotFallback.None;

            var types = fallback.ResolvedTypes
                .OrderBy(x => x.FullName, StringComparer.Ordinal)
                .Select(type => new SnapshotFallbackType(type,
                    fallback.ResolvedTypeLayers.TryGetValue(type, out var layers) ? layers.ToArray() : Array.Empty<Guid>(),
                    fallback.OverrideWarnedTypes.Contains(type)))
                .ToArray();

            var legacyFields = fallback.LegacyInjectedFields
                .Select(entry => new SnapshotLegacyField(entry.Key.DeclaringType ?? entry.Key.ReflectedType ?? typeof(object), entry.Key.Name, entry.Key.FieldType, entry.Value))
                .OrderBy(x => x.DeclaringType.FullName, StringComparer.Ordinal)
                .ThenBy(x => x.FieldName, StringComparer.Ordinal)
                .ToArray();

            return new SnapshotFallback(fallback.Resolver.GetType(), types, fallback.InjectAttributes.LegacyAttributes.ToArray(), legacyFields);
        }

        /// <summary>The key of <paramref name="instance"/> within this snapshot, the same for the same object everywhere. 0 for <c>null</c>.</summary>
        private int GetInstanceKey([CanBeNull] object instance)
        {
            if (instance == null) return 0;
            if (_instanceKeys.TryGetValue(instance, out var key)) return key;

            key = _instanceKeys.Count + 1;
            _instanceKeys.Add(instance, key);
            _instances.Add(key, new SnapshotInstance(key, instance.GetType(), new WeakReference(instance)));
            return key;
        }

        /// <summary>The layer <paramref name="mapId"/> is registered on, <see cref="Guid.Empty"/> when the map is gone.</summary>
        private Guid GetOwnerLayerId(Guid mapId) =>
            _container.Maps.TryGetValue(mapId, out var map) ? GetLayerId(map.LayerHandle) : Guid.Empty;

        private static Guid GetLayerId([CanBeNull] IInjectionLayerHandle layerHandle) =>
            layerHandle is IInternalInjectionLayerHandle internalHandle ? internalHandle.Layer?.Id ?? internalHandle.Id : Guid.Empty;
    }
}
