using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Enums;
using BetterInjectionSystem.Interfaces;

//TODO split CS file into more files and stucture it
namespace BetterInjectionSystem
{
    internal class InjectionSnapshot
    {
        private DiContainer _container;
        public SnapshotLayer RootLayer { get; private set; }

        public readonly Dictionary<Guid, SnapshotLayer> Layers = new();
        public readonly Dictionary<Guid, SnapshotMap> Maps = new();
        public readonly Dictionary<Guid, SnapshotBindData> Bindings = new();
        public readonly Dictionary<Guid, SnapshotInjectedObject> InjectedObjects = new();

        private InjectionSnapshot() { }

        /// <summary>
        /// Refreshes the snapshot from scratch to ensure a clean state.
        /// This is not meant to be called frequently as it's not a cheap opperation!
        /// </summary>
        public void Refresh()
        {
            lock (_container.SyncLock)
            {
                var rootLayer = _container.RootLayer;
                if (rootLayer == null) return;

                Clear();
                RootLayer = new SnapshotLayer(rootLayer);
                Layers.Add(rootLayer.Id, RootLayer);
                PopulateLayers(RootLayer, rootLayer);
            }
        }

        private void PopulateLayers(SnapshotLayer snapshotLayer, InjectionLayer layer)
        {
            foreach (var map in layer.Maps)
            {
                snapshotLayer.MapIds.Add(map.MapId);
                var snapshotMap = CreateSnapshotMap(layer, map);
                Maps.Add(map.MapId, snapshotMap);
            }

            foreach (var childLayer in layer.Children)
            {
                snapshotLayer.ChildLayerIds.Add(childLayer.Id);
                var snapshotChild = new SnapshotLayer(childLayer);
                Layers.Add(childLayer.Id, snapshotChild);
                PopulateLayers(snapshotChild, childLayer);
            }
        }

        private SnapshotMap CreateSnapshotMap(InjectionLayer layer, MapContext map)
        {
            var snapshotMap = new SnapshotMap(layer.Id, map);
            foreach (var (bindingId, bindData) in map.Bindings)
            {
                var snapshotBindData = new SnapshotBindData(bindData);
                Bindings.Add(bindingId, snapshotBindData);
            }

            return snapshotMap;
        }

        //TODO Gather resolved handles so they can be shown, in case someone is investigating that
        private void PopulateInjectedObjects()
        {
            //TODO filled out relevant dictionary and create objects so the links are generated and stored
        }

        private void Clear()
        {
            RootLayer = null;
            Layers.Clear();
            Maps.Clear();
            Bindings.Clear();
            InjectedObjects.Clear();
        }

        public static InjectionSnapshot Create()
        {
            var snapshot = new InjectionSnapshot
            {
                _container = Injector.Container
            };
            snapshot.Refresh();

            return snapshot;
        }
    }

    internal class SnapshotInjectedObject
    {
        public readonly object InjectedTarget;
        public readonly SnapshotInjectedField[] InjectedFields;

        private SnapshotInjectedObject(IInternalInjectedObjectHandle internalHandle)
        {
            InjectedTarget = internalHandle.Target;
            InjectedFields = new SnapshotInjectedField[internalHandle.FieldHandles.Count];
        }

        public static SnapshotInjectedObject Create(IInjectedObjectHandle injectedObjectHandle, Dictionary<Guid, SnapshotBindData> bindings)
        {
            if (injectedObjectHandle is IInternalInjectedObjectHandle internalHandle)
            {
                var instance = new SnapshotInjectedObject(internalHandle);
                for (var i = 0; i < instance.InjectedFields.Length; i++)
                {
                    var fieldHandle = internalHandle.FieldHandles[i];
                    //A field resolved through the fallback resolver has no binding
                    var resolvedBinding = fieldHandle.BindingType == BindType.Fallback ? null : bindings[fieldHandle.BindingPointer.BindingId];
                    instance.InjectedFields[i] = new SnapshotInjectedField(fieldHandle, resolvedBinding);
                }

                return instance;
            }

            throw new ArgumentException("InjectedObjectHandle must be of type IInternalInjectedObjectHandle");
        }
    }

    internal class SnapshotInjectedField
    {
        public readonly string FieldName;
        public readonly string FieldTypeName;
        public readonly string ResolvedBindingTypeName;
        public readonly BindingPointer ResolvedBindingPointer;

        public SnapshotInjectedField(IInjectedFieldHandle fieldHandle, SnapshotBindData resolvedBindData)
        {
            FieldName = fieldHandle.FieldInfo.Name;
            FieldTypeName = fieldHandle.FieldInfo.FieldType.Name;
            ResolvedBindingTypeName = resolvedBindData?.InstanceTypeName ?? $"{fieldHandle.Instance?.GetType().Name ?? fieldHandle.FieldInfo.FieldType.Name} (fallback resolver)";
            ResolvedBindingPointer = fieldHandle.BindingPointer;
        }
    }

    internal class SnapshotLayer
    {
        public readonly Guid Id;
        public readonly Guid ParentId;

        public readonly string LayerName;
        public readonly List<Guid> ChildLayerIds = new();
        public readonly List<Guid> MapIds = new();

        public SnapshotLayer(InjectionLayer layer)
        {
            Id = layer.Id;
            ParentId = layer.Parent?.Id ?? Guid.Empty;
            LayerName = layer.LayerName;
        }
    }

    internal class SnapshotMap
    {
        public readonly Guid Id;
        public readonly Guid LayerId;
        public readonly string MapTypeName;
        public readonly Guid[] BindingIds;

        public SnapshotMap(Guid layerId, MapContext mapContext)
        {
            Id = mapContext.MapId;
            LayerId = layerId;
            MapTypeName = mapContext.Map.GetType().Name;
            BindingIds = mapContext.Bindings.Keys.ToArray();
        }
    }

    internal class SnapshotBindData
    {
        public readonly Guid Id;
        public readonly BindType BindType;
        public readonly string InstanceTypeName;
        public readonly string[] AliasTypeNames;

        public SnapshotBindData(IBindData bindingData)
        {
            Id = bindingData.Id;
            BindType = bindingData.BindType;
            InstanceTypeName = bindingData.InstanceType.Name;
            AliasTypeNames = bindingData.Alias.Types.Select(x => x.Name).ToArray();
        }
    }
}
