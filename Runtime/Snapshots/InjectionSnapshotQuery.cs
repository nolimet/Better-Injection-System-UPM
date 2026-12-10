using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>Lookups over an <see cref="InjectionSnapshot"/>. Plain C# with no Unity dependency, the editor window only displays what it returns.</summary>
    internal sealed class InjectionSnapshotQuery
    {
        [NotNull] public InjectionSnapshot Snapshot { get; }

        private readonly Dictionary<int, int> _instanceUseCounts = new();

        public InjectionSnapshotQuery([NotNull] InjectionSnapshot snapshot)
        {
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));

            foreach (var field in snapshot.InjectedTargets.SelectMany(x => x.Fields)) CountUse(field.CurrentInstanceKey);
            foreach (var handle in snapshot.InstanceHandles) CountUse(handle.InstanceKey);
        }

        /// <summary>The layer and its ancestors, the layer first and the root last. Empty for an unknown id.</summary>
        [NotNull]
        public IReadOnlyList<SnapshotLayer> PathToRoot(Guid layerId)
        {
            var path = new List<SnapshotLayer>();
            while (Snapshot.Layers.TryGetValue(layerId, out var layer))
            {
                path.Add(layer);
                layerId = layer.ParentId;
            }

            return path;
        }

        /// <summary>The bindings registered on <paramref name="layerId"/> itself, in map order.</summary>
        [NotNull]
        public IEnumerable<SnapshotBinding> BindingsOnLayer(Guid layerId) =>
            Snapshot.Layers.TryGetValue(layerId, out var layer)
                ? layer.MapIds.Where(Snapshot.Maps.ContainsKey).SelectMany(mapId => Snapshot.Maps[mapId].BindingIds).Where(Snapshot.Bindings.ContainsKey).Select(id => Snapshot.Bindings[id])
                : Enumerable.Empty<SnapshotBinding>();

        /// <summary>Every binding, on any layer, that provides <paramref name="type"/> as instance type or alias.</summary>
        [NotNull]
        public IEnumerable<SnapshotBinding> FindProviders([NotNull] Type type) => Snapshot.Bindings.Values.Where(binding => binding.ProvidedTypes.Contains(type));

        public bool HasBindingAnywhere([NotNull] Type type) => FindProviders(type).Any();

        /// <summary>The types <paramref name="layerId"/> provides itself that an ancestor also provides, with the ancestor binding it overrides.</summary>
        [NotNull]
        public IReadOnlyList<SnapshotOverride> LayerOverrides(Guid layerId)
        {
            var overrides = new List<SnapshotOverride>();
            var ancestors = PathToRoot(layerId).Skip(1).ToArray();
            if (ancestors.Length == 0 || !Snapshot.Layers.TryGetValue(layerId, out var layer)) return overrides;

            foreach (var entry in layer.ResolvedTypes)
            {
                if (entry.OwnerLayerId != layerId || !Snapshot.Bindings.TryGetValue(entry.BindingId, out var binding)) continue;

                var overridden = ancestors.SelectMany(ancestor => BindingsOnLayer(ancestor.Id).Reverse()).FirstOrDefault(x => x.ProvidedTypes.Contains(entry.Type));
                if (overridden != null) overrides.Add(new SnapshotOverride(entry.Type, binding, overridden));
            }

            return overrides;
        }

        /// <summary>How <paramref name="type"/> resolves on <paramref name="layerId"/> with the current registrations, see <see cref="SnapshotResolution"/>.</summary>
        [NotNull]
        public SnapshotResolution ExplainResolution(Guid layerId, [NotNull] Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));

            SnapshotBinding winner = null;
            if (Snapshot.Layers.TryGetValue(layerId, out var layer))
            {
                var entry = layer.ResolvedTypes.FirstOrDefault(x => x.Type == type);
                if (entry != null) Snapshot.Bindings.TryGetValue(entry.BindingId, out winner);
            }

            //Within a layer a later map wins, so each layer is searched from its last binding
            var shadowed = PathToRoot(layerId)
                .SelectMany(x => BindingsOnLayer(x.Id).Reverse())
                .Where(binding => binding != winner && binding.ProvidedTypes.Contains(type))
                .ToArray();

            var fallback = Snapshot.Fallback;
            SnapshotResolutionKind kind;
            if (fallback.IsRegistered && fallback.ResolvedTypes.Any(x => x.Type == type)) kind = SnapshotResolutionKind.Fallback;
            else if (winner != null) kind = SnapshotResolutionKind.Binding;
            else kind = fallback.IsRegistered ? SnapshotResolutionKind.FallbackIfItCanResolve : SnapshotResolutionKind.Unresolvable;

            return new SnapshotResolution(type, layerId, kind, winner, shadowed);
        }

        /// <summary>
        /// The injected targets whose type, a field's requested type or an injected instance's type contains <paramref name="text"/> (ignoring case).
        /// An empty text returns every target.
        /// </summary>
        [NotNull]
        public IEnumerable<SnapshotInjectedTarget> FindTargets([CanBeNull] string text) =>
            Snapshot.InjectedTargets.Where(target => SnapshotTypeNames.Matches(target.TargetType, text) ||
                                                     target.Fields.Any(field => SnapshotTypeNames.Matches(field.RequestedType, text) ||
                                                                                SnapshotTypeNames.Matches(GetInstance(field.CurrentInstanceKey)?.Type, text)));

        /// <summary>The injected targets on <paramref name="layerId"/>.</summary>
        [NotNull]
        public IEnumerable<SnapshotInjectedTarget> TargetsOnLayer(Guid layerId) => Snapshot.InjectedTargets.Where(x => x.LayerId == layerId);

        /// <summary>The injected fields set from <paramref name="mapId"/>.</summary>
        [NotNull]
        public IEnumerable<SnapshotInjectedField> FieldsFromMap(Guid mapId) => Snapshot.InjectedTargets.SelectMany(x => x.Fields).Where(x => !x.IsFallback && x.MapId == mapId);

        /// <summary>The injected fields set from <paramref name="bindingId"/>.</summary>
        [NotNull]
        public IEnumerable<SnapshotInjectedField> FieldsFromBinding(Guid bindingId) =>
            Snapshot.InjectedTargets.SelectMany(x => x.Fields).Where(x => !x.IsFallback && x.BindingId == bindingId);

        /// <summary>The injected fields of type <paramref name="type"/> set by the fallback resolver.</summary>
        [NotNull]
        public IEnumerable<SnapshotInjectedField> FallbackFields([NotNull] Type type) =>
            Snapshot.InjectedTargets.SelectMany(x => x.Fields).Where(x => x.IsFallback && x.RequestedType == type);

        /// <summary>The currently injected fields that are the field <paramref name="legacyField"/> describes, injected because of its legacy attribute.</summary>
        [NotNull]
        public IEnumerable<SnapshotInjectedField> LegacyFieldInjections([NotNull] SnapshotLegacyField legacyField) =>
            Snapshot.InjectedTargets.SelectMany(x => x.Fields)
                .Where(x => x.IsLegacy && x.DeclaringType == legacyField.DeclaringType && x.FieldName == legacyField.FieldName);

        /// <summary>The instance handles of type <paramref name="type"/> resolved through the fallback resolver.</summary>
        [NotNull]
        public IEnumerable<SnapshotInstanceHandle> FallbackHandles([NotNull] Type type) => Snapshot.InstanceHandles.Where(x => x.IsFallback && x.RequestedType == type);

        [CanBeNull]
        public SnapshotInjectedTarget GetTarget(int targetId) => targetId >= 1 && targetId <= Snapshot.InjectedTargets.Count ? Snapshot.InjectedTargets[targetId - 1] : null;

        [CanBeNull]
        public SnapshotInstance GetInstance(int key) => Snapshot.Instances.TryGetValue(key, out var instance) ? instance : null;

        /// <summary>How many fields and instance handles currently hold the instance with <paramref name="key"/>: more than 1 means it is shared.</summary>
        public int InstanceUseCount(int key) => _instanceUseCounts.TryGetValue(key, out var count) ? count : 0;

        /// <summary>The display name of a layer, "(released layer)" for an id that is not in the snapshot.</summary>
        [NotNull]
        public string LayerName(Guid layerId) => Snapshot.Layers.TryGetValue(layerId, out var layer) ? layer.DisplayName : "(released layer)";

        private void CountUse(int key)
        {
            if (key == 0) return;
            _instanceUseCounts[key] = InstanceUseCount(key) + 1;
        }
    }
}
