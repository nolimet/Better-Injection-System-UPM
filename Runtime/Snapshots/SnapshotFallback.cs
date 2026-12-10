using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>The registered fallback resolver and what went through it.</summary>
    internal sealed class SnapshotFallback
    {
        public static readonly SnapshotFallback None = new(null, Array.Empty<SnapshotFallbackType>(), Array.Empty<Type>(), Array.Empty<SnapshotLegacyField>());

        public bool IsRegistered => ResolverType != null;
        [CanBeNull] public Type ResolverType { get; }

        /// <summary>Every type resolved through the fallback resolver since it was registered, sorted by name.</summary>
        [NotNull] public IReadOnlyList<SnapshotFallbackType> ResolvedTypes { get; }

        /// <summary>The legacy attributes of the old injection system that mark a field to inject while the fallback resolver is registered.</summary>
        [NotNull] public IReadOnlyList<Type> LegacyInjectAttributes { get; }

        /// <summary>Every field injected because of a legacy attribute since the fallback resolver was registered, sorted by declaring type and name.</summary>
        [NotNull] public IReadOnlyList<SnapshotLegacyField> LegacyFields { get; }

        public SnapshotFallback([CanBeNull] Type resolverType, [NotNull] IReadOnlyList<SnapshotFallbackType> resolvedTypes, [NotNull] IReadOnlyList<Type> legacyInjectAttributes,
            [NotNull] IReadOnlyList<SnapshotLegacyField> legacyFields)
        {
            ResolverType = resolverType;
            ResolvedTypes = resolvedTypes;
            LegacyInjectAttributes = legacyInjectAttributes;
            LegacyFields = legacyFields;
        }
    }
}
