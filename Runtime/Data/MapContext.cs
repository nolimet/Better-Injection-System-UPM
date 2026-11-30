using System;
using System.Collections.Generic;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Data
{
    internal sealed class MapContext : IDisposable
    {
        internal bool IsDisposed { get; private set; }
        internal readonly Guid MapId = Guid.NewGuid();

        internal IInjectionMap Map { get; private set; }
        internal IInjectionLayerHandle LayerHandle { get; private set; }
        internal IInjectionMapHandle MapHandle { get; set; }

        internal readonly Dictionary<Guid, IBindData> Bindings = new();
        internal readonly Dictionary<Guid, IInjectionInstanceHandle> InstanceHandles = new();
        internal readonly Dictionary<Guid, IInjectedFieldHandle> InjectedFieldHandles = new();

        public MapContext(IInjectionMap map, IInjectionLayerHandle layerHandle)
        {
            Map = map;
            LayerHandle = layerHandle;
        }

        public IBindData this[Guid bindingId] => Bindings[bindingId];

        public void AddBinding(IBindData binding)
        {
            Bindings[binding.Id] = binding;
        }

        public void RemoveBinding<T>() where T : class
        {
            var removedType = typeof(T);
            foreach (var kv in Bindings)
                if (kv.Value.InstanceType == removedType)
                {
                    if (kv.Value is IDisposable disposable) disposable.Dispose();
                    Bindings.Remove(kv.Key);
                    break;
                }
        }

        public void Dispose()
        {
            IsDisposed = true;

            foreach (var handle in InstanceHandles.Values) handle.Dispose();
            foreach (var handle in InjectedFieldHandles.Values) handle.Dispose();

            foreach (var binding in Bindings.Values)
                if (binding is IDisposable disposable)
                    disposable.Dispose();

            Bindings.Clear();
            InstanceHandles.Clear();
            InjectedFieldHandles.Clear();

            Map = null;
            MapHandle = null;
            LayerHandle = null;
        }
    }
}
