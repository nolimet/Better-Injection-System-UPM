using System;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Data
{
    /// <summary>What a binding holds at one moment, read without creating anything. Only for diagnostics (<see cref="Snapshots.InjectionSnapshot"/>).</summary>
    internal readonly struct BindingInstanceState
    {
        /// <summary>Whether the binding holds its singleton instance. Always <c>true</c> for an instance binding.</summary>
        public readonly bool HasSingletonInstance;

        /// <summary>The ids of the layers a cached binding holds an instance for.</summary>
        [NotNull] public readonly Guid[] CachedLayerIds;

        /// <summary>The idle instances waiting in the pool of a pooled binding.</summary>
        public readonly int PooledIdleCount;

        /// <summary>The maximum pool size of a pooled binding, 0 for other lifetimes.</summary>
        public readonly int MaxPoolSize;

        public BindingInstanceState(bool hasSingletonInstance, [NotNull] Guid[] cachedLayerIds, int pooledIdleCount, int maxPoolSize)
        {
            HasSingletonInstance = hasSingletonInstance;
            CachedLayerIds = cachedLayerIds;
            PooledIdleCount = pooledIdleCount;
            MaxPoolSize = maxPoolSize;
        }
    }
}
