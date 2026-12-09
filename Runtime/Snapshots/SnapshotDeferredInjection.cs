using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A <c>DeferInjection</c> that is still waiting for bindings.</summary>
    internal sealed class SnapshotDeferredInjection
    {
        [NotNull] public Type TargetType { get; }
        public Guid LayerId { get; }

        /// <summary>The field types the injection needs.</summary>
        [NotNull] public IReadOnlyList<Type> RequiredTypes { get; }

        /// <summary>The required types the layer has no binding for (and that never went through the fallback resolver). The fallback resolver is not asked.</summary>
        [NotNull] public IReadOnlyList<Type> MissingTypes { get; }

        [NotNull] public WeakReference Reference { get; }

        public SnapshotDeferredInjection([NotNull] Type targetType, Guid layerId, [NotNull] IReadOnlyList<Type> requiredTypes, [NotNull] IReadOnlyList<Type> missingTypes,
            [NotNull] WeakReference reference)
        {
            TargetType = targetType;
            LayerId = layerId;
            RequiredTypes = requiredTypes;
            MissingTypes = missingTypes;
            Reference = reference;
        }
    }
}
