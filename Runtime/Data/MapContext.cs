using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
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

        /// <summary>
        /// Releases the map. The bindings go first, in reverse order of binding, so a singleton is disposed while its own
        /// <c>[Inject]</c> fields are still set. The handles that are left are released after that.
        /// Every step runs even when an earlier one throws: a single failure is rethrown as is, several in an <see cref="AggregateException"/>.
        /// </summary>
        public void Dispose()
        {
            IsDisposed = true;
            List<Exception> exceptions = null;

            //Copied, a singleton that releases its own injection while it is disposed changes these collections
            var bindings = new List<IBindData>(Bindings.Values);
            for (var i = bindings.Count - 1; i >= 0; i--)
                if (bindings[i] is IDisposable disposable)
                    Run(disposable.Dispose, ref exceptions);

            foreach (var handle in new List<IInjectionInstanceHandle>(InstanceHandles.Values)) Run(handle.Dispose, ref exceptions);
            foreach (var handle in new List<IInjectedFieldHandle>(InjectedFieldHandles.Values)) Run(handle.Dispose, ref exceptions);

            Bindings.Clear();
            InstanceHandles.Clear();
            InjectedFieldHandles.Clear();

            Map = null;
            MapHandle = null;
            LayerHandle = null;

            if (exceptions == null) return;
            if (exceptions.Count == 1) ExceptionDispatchInfo.Capture(exceptions[0]).Throw();
            throw new AggregateException(exceptions);
        }

        private static void Run(Action release, ref List<Exception> exceptions)
        {
            try
            {
                release();
            }
            catch (Exception e)
            {
                (exceptions ??= new List<Exception>()).Add(e);
            }
        }
    }
}
