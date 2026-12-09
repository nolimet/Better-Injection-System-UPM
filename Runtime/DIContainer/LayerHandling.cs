using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Data.Handles;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem
{
    public partial class DiContainer
    {
        internal IInjectionLayerHandle GetRootLayer()
        {
            lock (SyncLock)
            {
                if (RootLayer == null)
                {
                    RootLayer = new InjectionLayer(null, null);
                    MarkChanged();
                }

                return new InjectionLayerHandle(RootLayer, ReleaseLayer);
            }
        }

        internal IInjectionLayerHandle AddLayer(IInjectionLayerHandle parent, string layerName)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            ExtinguishedHandleException.ThrowIfExtinguished(parent);

            if (parent is not IInternalInjectionLayerHandle parentLayer) throw new ArgumentNullException(nameof(parent));

            InjectionLayerHandle handle;
            lock (SyncLock)
            {
                var layer = new InjectionLayer(parentLayer.Layer, layerName);
                handle = new InjectionLayerHandle(layer, ReleaseLayer);
                parentLayer.Layer.Children.Add(layer);
                layer.RebuildResolvedTypes();
                LayerHandles.Add(layer.Id, handle);
                if (!string.IsNullOrEmpty(layerName))
                    LayerHandlesByName.Add(layerName, handle);
                MarkChanged();
            }

            return handle;
        }

        public bool LayerContainsType(Type type, IInjectionLayerHandle layer)
        {
            if (layer == null) throw new ArgumentNullException(nameof(layer));
            ExtinguishedHandleException.ThrowIfExtinguished(layer);
            if (layer is not IInternalInjectionLayerHandle internalLayer) throw new InvalidArgumentTypeException(nameof(layer), typeof(IInternalInjectionLayerHandle), layer.GetType());

            lock (SyncLock)
            {
                return internalLayer.Layer.CanResolve(type);
            }
        }

        internal IInjectionLayerHandle GetLayer(string layerName)
        {
            if (layerName == null) throw new ArgumentNullException(nameof(layerName));

            lock (SyncLock)
            {
                return LayerHandlesByName.GetValueOrDefault(layerName);
            }
        }

        internal bool TryGetLayer(string layerName, out IInjectionLayerHandle layer)
        {
            if (layerName == null) throw new ArgumentNullException(nameof(layerName));

            lock (SyncLock)
            {
                if (LayerHandlesByName.TryGetValue(layerName, out layer))
                    return true;
            }

            layer = null;
            return false;
        }

        internal void ClearRootLayer()
        {
            lock (SyncLock)
            {
                try
                {
                    if (RootLayer == null) return;

                    MarkChanged();
                    InstanceResolver.Clear();
                    ObjectResolver.Clear();
                    foreach (var handle in LayerHandles.Values.ToArray()) handle.Dispose();

                    LayerHandles.Clear();
                    LayerHandlesByName.Clear();

                    RootLayer.Dispose();
                    RootLayer = null;
                }
                finally
                {
                    //Resets the whole container, so the fallback resolver is unregistered as well
                    Fallback?.Handle.Dispose();
                }
            }
        }

        private void ReleaseLayer(IInjectionLayerHandle handle)
        {
            if (handle.IsExtinguished) return;
            if (handle is not IInternalInjectionLayerHandle layerHandle) return;

            lock (SyncLock)
            {
                if (layerHandle.Layer == RootLayer) throw new InvalidOperationException("Cannot release top layer, use clear Layers instead");

                var layer = layerHandle.Layer;
                MarkChanged();

                foreach (var childLayer in layer.Children.ToArray())
                    if (LayerHandles.TryGetValue(childLayer.Id, out var childLayerHandle))
                        ReleaseLayer(childLayerHandle);

                RemoveCachedInstancesForLayer(layer.Id);

                layer.Dispose();
                layerHandle.InternalDispose();
                LayerHandles.Remove(layerHandle.Id);
                if (layer.LayerName != null) LayerHandlesByName.Remove(layer.LayerName);
            }

            return;

            void RemoveCachedInstancesForLayer(Guid layerId)
            {
                foreach (var bindingContext in Maps.Values)
                foreach (var binding in bindingContext.Bindings.Values)
                    if (binding is IFactoryBinding factoryBinding)
                        factoryBinding.RemoveInstanceForLayer(layerId);
            }
        }
    }
}
