using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>
    /// Explains how <see cref="Type"/> resolves on a layer right now, from the snapshot's registrations. It describes the current state, not how an
    /// earlier injection was resolved: for that, use the provenance an injected field recorded (<see cref="SnapshotInjectedField"/>).
    /// </summary>
    internal sealed class SnapshotResolution
    {
        [NotNull] public Type Type { get; }
        public Guid LayerId { get; }
        public SnapshotResolutionKind Kind { get; }

        /// <summary>The binding that supplies it, <c>null</c> when none does. For <see cref="SnapshotResolutionKind.Fallback"/> it is the binding that is skipped.</summary>
        [CanBeNull] public SnapshotBinding Winner { get; }

        /// <summary>The other bindings on the layer and its ancestors that provide the type but lose, nearest layer first.</summary>
        [NotNull] public IReadOnlyList<SnapshotBinding> Shadowed { get; }

        public SnapshotResolution([NotNull] Type type, Guid layerId, SnapshotResolutionKind kind, [CanBeNull] SnapshotBinding winner, [NotNull] IReadOnlyList<SnapshotBinding> shadowed)
        {
            Type = type;
            LayerId = layerId;
            Kind = kind;
            Winner = winner;
            Shadowed = shadowed;
        }
    }
}
