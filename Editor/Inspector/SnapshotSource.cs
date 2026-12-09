using System;
using BetterInjectionSystem.Snapshots;

namespace BetterInjectionSystem.Editor.Inspector
{
    /// <summary>
    /// Holds the snapshot the window shows. With auto refresh on, <see cref="Poll"/> takes a new one only when the container's version changed,
    /// so an idle container costs one number comparison per poll. The window never reads the container itself, only snapshots.
    /// </summary>
    internal sealed class SnapshotSource
    {
        public InjectionSnapshotQuery Current { get; private set; }

        public bool AutoRefresh { get; set; } = true;

        /// <summary>Whether the container changed since <see cref="Current"/> was taken.</summary>
        public bool IsStale => Current == null || Current.Snapshot.Version != Injector.Container.Version;

        /// <summary>A new snapshot was taken.</summary>
        public event Action Refreshed;

        public void Refresh()
        {
            Current = new InjectionSnapshotQuery(InjectionSnapshot.Capture());
            Refreshed?.Invoke();
        }

        /// <summary>Called on a timer: refreshes when auto refresh is on and the container changed.</summary>
        public void Poll()
        {
            if (AutoRefresh && IsStale) Refresh();
        }
    }
}
