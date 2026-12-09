using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>
    /// A read-only copy of the state of a <see cref="DiContainer"/> at one moment, for diagnostics such as the editor's Injection Inspector.
    /// Taking it changes nothing: it does not create the root layer, instances or handles, and does not call the fallback resolver or other user code.
    /// It holds no strong reference to an injected object or instance, those are held through <see cref="WeakReference"/>.
    /// Ids of layers, maps and bindings are the container's own, so they match between snapshots of the same session; target and instance ids only hold within one snapshot.
    /// </summary>
    internal sealed class InjectionSnapshot
    {
        /// <summary>The container's <see cref="DiContainer.Version"/> when the snapshot was taken, compare it with the current one to see whether the snapshot is out of date.</summary>
        public ulong Version { get; }

        public DateTime CapturedAtUtc { get; }

        /// <summary><see cref="Guid.Empty"/> when the container has no root layer yet.</summary>
        public Guid RootLayerId { get; }

        public bool HasRoot => RootLayerId != Guid.Empty;

        /// <summary>Every layer, parents before their children.</summary>
        [NotNull] public IReadOnlyDictionary<Guid, SnapshotLayer> Layers { get; }

        [NotNull] public IReadOnlyDictionary<Guid, SnapshotMap> Maps { get; }
        [NotNull] public IReadOnlyDictionary<Guid, SnapshotBinding> Bindings { get; }
        [NotNull] public IReadOnlyDictionary<int, SnapshotInstance> Instances { get; }
        [NotNull] public IReadOnlyList<SnapshotInjectedTarget> InjectedTargets { get; }
        [NotNull] public IReadOnlyList<SnapshotInstanceHandle> InstanceHandles { get; }
        [NotNull] public IReadOnlyList<SnapshotDeferredInjection> PendingInjections { get; }
        [NotNull] public SnapshotFallback Fallback { get; }

        internal InjectionSnapshot(ulong version, DateTime capturedAtUtc, Guid rootLayerId, [NotNull] IReadOnlyDictionary<Guid, SnapshotLayer> layers,
            [NotNull] IReadOnlyDictionary<Guid, SnapshotMap> maps, [NotNull] IReadOnlyDictionary<Guid, SnapshotBinding> bindings,
            [NotNull] IReadOnlyDictionary<int, SnapshotInstance> instances, [NotNull] IReadOnlyList<SnapshotInjectedTarget> injectedTargets,
            [NotNull] IReadOnlyList<SnapshotInstanceHandle> instanceHandles, [NotNull] IReadOnlyList<SnapshotDeferredInjection> pendingInjections,
            [NotNull] SnapshotFallback fallback)
        {
            Version = version;
            CapturedAtUtc = capturedAtUtc;
            RootLayerId = rootLayerId;
            Layers = layers;
            Maps = maps;
            Bindings = bindings;
            Instances = instances;
            InjectedTargets = injectedTargets;
            InstanceHandles = instanceHandles;
            PendingInjections = pendingInjections;
            Fallback = fallback;
        }

        /// <summary>Takes a snapshot of the process-wide container behind <see cref="Injector"/>.</summary>
        [NotNull]
        public static InjectionSnapshot Capture() => Capture(Injector.Container);

        /// <summary>Takes a snapshot of <paramref name="container"/>. Holds the container lock while copying, never while anything is drawn.</summary>
        [NotNull]
        public static InjectionSnapshot Capture([NotNull] DiContainer container)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));
            return new InjectionSnapshotBuilder(container).Build();
        }
    }
}
