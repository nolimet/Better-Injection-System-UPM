using System;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A type a layer provides itself that an ancestor layer also provides: the layer's binding wins for the layer and its descendants.</summary>
    internal sealed class SnapshotOverride
    {
        [NotNull] public Type Type { get; }

        /// <summary>The binding of the layer itself, the one that wins.</summary>
        [NotNull] public SnapshotBinding Binding { get; }

        /// <summary>The binding of the nearest ancestor that provides the type too.</summary>
        [NotNull] public SnapshotBinding Overridden { get; }

        public SnapshotOverride([NotNull] Type type, [NotNull] SnapshotBinding binding, [NotNull] SnapshotBinding overridden)
        {
            Type = type;
            Binding = binding;
            Overridden = overridden;
        }
    }
}
