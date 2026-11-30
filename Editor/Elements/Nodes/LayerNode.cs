using System;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Elements.Nodes
{
    internal sealed class LayerNode : BaseNode
    {
        public readonly Guid LayerId;

        public LayerNode(SnapshotLayer layer)
        {
            LayerId = layer.Id;

            Add(new Label($"{layer.LayerName}({LayerId:N})"));
            Add(new Label(GetStats(layer)));
        }

        private string GetStats(SnapshotLayer layer)
        {
            return $"Maps:{layer.MapIds.Count}\nChildren:{layer.ChildLayerIds.Count}";
        }
    }
}
