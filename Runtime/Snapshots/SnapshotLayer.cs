using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A layer as it was when the snapshot was taken.</summary>
    internal sealed class SnapshotLayer
    {
        public Guid Id { get; }

        /// <summary>The name the layer was created with, <c>null</c> for the root layer and unnamed layers.</summary>
        [CanBeNull] public string Name { get; }

        /// <summary><see cref="Guid.Empty"/> for the root layer.</summary>
        public Guid ParentId { get; }

        /// <summary>0 for the root layer.</summary>
        public int Depth { get; }

        [NotNull] public IReadOnlyList<Guid> ChildIds { get; }
        [NotNull] public IReadOnlyList<Guid> MapIds { get; }

        /// <summary>Every type the layer resolves (its own bindings and those of its ancestors) with the binding that wins, sorted by type name.</summary>
        [NotNull] public IReadOnlyList<SnapshotResolvedType> ResolvedTypes { get; }

        public bool IsRoot => ParentId == Guid.Empty;

        /// <summary>The name, "Root" for the root layer, "(unnamed)" for a layer without a name.</summary>
        [NotNull] public string DisplayName => Name ?? (IsRoot ? "Root" : "(unnamed)");

        public SnapshotLayer(Guid id, [CanBeNull] string name, Guid parentId, int depth, [NotNull] IReadOnlyList<Guid> childIds, [NotNull] IReadOnlyList<Guid> mapIds,
            [NotNull] IReadOnlyList<SnapshotResolvedType> resolvedTypes)
        {
            Id = id;
            Name = name;
            ParentId = parentId;
            Depth = depth;
            ChildIds = childIds;
            MapIds = mapIds;
            ResolvedTypes = resolvedTypes;
        }
    }
}
