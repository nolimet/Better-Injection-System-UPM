using System;
using System.Collections.Generic;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Resolvers;

namespace BetterInjectionSystem
{
    public partial class DiContainer
    {
        internal readonly Dictionary<Guid, IInjectionLayerHandle> LayerHandles = new();
        internal readonly Dictionary<string, IInjectionLayerHandle> LayerHandlesByName = new();
        internal readonly Dictionary<Guid, MapContext> Maps = new();

        internal readonly InstanceResolver InstanceResolver;
        internal readonly ObjectResolver ObjectResolver;

        public DiContainer()
        {
            InstanceResolver = new InstanceResolver(this);
            ObjectResolver = new ObjectResolver(this);
        }

        internal object SyncLock { get; } = new();

        internal InjectionLayer RootLayer { get; private set; }
    }
}
