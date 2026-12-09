using System;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>An entry of a layer's resolution table: <see cref="Type"/> resolves to <see cref="BindingId"/> of <see cref="MapId"/>, registered on <see cref="OwnerLayerId"/>.</summary>
    internal sealed class SnapshotResolvedType
    {
        [NotNull] public Type Type { get; }
        public Guid MapId { get; }
        public Guid BindingId { get; }

        /// <summary>The layer the winning map is registered on: the layer itself, or the ancestor it inherits the binding from.</summary>
        public Guid OwnerLayerId { get; }

        public SnapshotResolvedType([NotNull] Type type, Guid mapId, Guid bindingId, Guid ownerLayerId)
        {
            Type = type;
            MapId = mapId;
            BindingId = bindingId;
            OwnerLayerId = ownerLayerId;
        }
    }
}
