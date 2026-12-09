using System;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>
    /// An object instance seen in the snapshot (injected into a field or held by an instance handle), identified by reference within this snapshot only.
    /// Held weakly: the snapshot never keeps an instance alive.
    /// </summary>
    internal sealed class SnapshotInstance
    {
        /// <summary>1 and up, unique within one snapshot. The same object gets the same key everywhere in the snapshot, so a shared singleton is recognizable.</summary>
        public int Key { get; }

        [NotNull] public Type Type { get; }
        [NotNull] public WeakReference Reference { get; }

        public SnapshotInstance(int key, [NotNull] Type type, [NotNull] WeakReference reference)
        {
            Key = key;
            Type = type;
            Reference = reference;
        }
    }
}
