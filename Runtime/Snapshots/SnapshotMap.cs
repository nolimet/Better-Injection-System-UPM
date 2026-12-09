using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A registered map.</summary>
    internal sealed class SnapshotMap
    {
        public Guid Id { get; }
        [NotNull] public Type MapType { get; }
        public Guid OwnerLayerId { get; }
        [NotNull] public IReadOnlyList<Guid> BindingIds { get; }

        /// <summary>The <c>[Inject]</c> fields currently set from this map's bindings.</summary>
        public int InjectedFieldCount { get; }

        /// <summary>The <c>ResolveHandle</c> handles resolved from this map's bindings.</summary>
        public int InstanceHandleCount { get; }

        public SnapshotMap(Guid id, [NotNull] Type mapType, Guid ownerLayerId, [NotNull] IReadOnlyList<Guid> bindingIds, int injectedFieldCount, int instanceHandleCount)
        {
            Id = id;
            MapType = mapType;
            OwnerLayerId = ownerLayerId;
            BindingIds = bindingIds;
            InjectedFieldCount = injectedFieldCount;
            InstanceHandleCount = instanceHandleCount;
        }
    }
}
