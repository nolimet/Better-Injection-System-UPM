using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>An object injected with <c>Inject</c> (or a completed <c>DeferInjection</c>), held weakly.</summary>
    internal sealed class SnapshotInjectedTarget
    {
        /// <summary>1 and up, unique within one snapshot.</summary>
        public int Id { get; }

        [NotNull] public Type TargetType { get; }

        /// <summary>The layer the object was injected on, which is also the layer every field was requested from.</summary>
        public Guid LayerId { get; }

        /// <summary>Whether the object was injected through <c>DeferInjection</c>.</summary>
        public bool WasDeferred { get; }

        [NotNull] public IReadOnlyList<SnapshotInjectedField> Fields { get; }
        [NotNull] public WeakReference Reference { get; }

        public SnapshotInjectedTarget(int id, [NotNull] Type targetType, Guid layerId, bool wasDeferred, [NotNull] IReadOnlyList<SnapshotInjectedField> fields, [NotNull] WeakReference reference)
        {
            Id = id;
            TargetType = targetType;
            LayerId = layerId;
            WasDeferred = wasDeferred;
            Fields = fields;
            Reference = reference;
        }
    }
}
