using System;
using BetterInjectionSystem.Enums;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>A handle returned by <c>ResolveHandle</c> that has not been released.</summary>
    internal sealed class SnapshotInstanceHandle
    {
        [NotNull] public Type RequestedType { get; }
        public BindType BindType { get; }
        public bool IsFallback => BindType == BindType.Fallback;
        public Guid MapId { get; }
        public Guid BindingId { get; }
        public Guid RequestingLayerId { get; }
        public Guid OwnerLayerId { get; }

        /// <summary>The <see cref="SnapshotInstance.Key"/> of the instance, 0 while <c>GetInstance</c> has not been called (handles are lazy).</summary>
        public int InstanceKey { get; }

        public bool IsResolved => InstanceKey != 0;

        public SnapshotInstanceHandle([NotNull] Type requestedType, BindType bindType, Guid mapId, Guid bindingId, Guid requestingLayerId, Guid ownerLayerId, int instanceKey)
        {
            RequestedType = requestedType;
            BindType = bindType;
            MapId = mapId;
            BindingId = bindingId;
            RequestingLayerId = requestingLayerId;
            OwnerLayerId = ownerLayerId;
            InstanceKey = instanceKey;
        }
    }
}
