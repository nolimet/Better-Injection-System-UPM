using System;

namespace BetterInjectionSystem.Data
{
    internal readonly struct BindingPointer
    {
        public readonly Guid BindingId;
        public readonly Guid MapId;
        public readonly Guid LayerId;

        public BindingPointer(Guid bindingId, Guid mapId, Guid layerId)
        {
            BindingId = bindingId;
            MapId = mapId;
            LayerId = layerId;
        }
    }
}
