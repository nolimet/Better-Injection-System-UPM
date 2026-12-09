using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A type that went through the fallback resolver.</summary>
    internal sealed class SnapshotFallbackType
    {
        [NotNull] public Type Type { get; }

        /// <summary>The layers it was resolved through the fallback on, released layers included.</summary>
        [NotNull] public IReadOnlyList<Guid> LayerIds { get; }

        /// <summary>
        /// Whether it was resolved through the fallback although the layer binds it: a type that went through the fallback once keeps doing so
        /// until the fallback resolver is unregistered.
        /// </summary>
        public bool SkippedLayerBinding { get; }

        public SnapshotFallbackType([NotNull] Type type, [NotNull] IReadOnlyList<Guid> layerIds, bool skippedLayerBinding)
        {
            Type = type;
            LayerIds = layerIds;
            SkippedLayerBinding = skippedLayerBinding;
        }
    }
}
