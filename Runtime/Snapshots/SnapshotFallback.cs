using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>The registered fallback resolver and what went through it.</summary>
    internal sealed class SnapshotFallback
    {
        public static readonly SnapshotFallback None = new(null, Array.Empty<SnapshotFallbackType>());

        public bool IsRegistered => ResolverType != null;
        [CanBeNull] public Type ResolverType { get; }

        /// <summary>Every type resolved through the fallback resolver since it was registered, sorted by name.</summary>
        [NotNull] public IReadOnlyList<SnapshotFallbackType> ResolvedTypes { get; }

        public SnapshotFallback([CanBeNull] Type resolverType, [NotNull] IReadOnlyList<SnapshotFallbackType> resolvedTypes)
        {
            ResolverType = resolverType;
            ResolvedTypes = resolvedTypes;
        }
    }
}
