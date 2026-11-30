using System;
using System.Collections.Generic;
using BetterInjectionSystem.Editor.Elements.Nodes;
using UnityEngine;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Elements
{
    internal class NodeCanvas : VisualElement
    {
        private const float CanvasPadding = 20f;
        private const float ArrowLength = 10f;
        private const float ArrowWidth = 8f;

        private readonly Dictionary<Guid, BaseNode> _nodes = new();
        private readonly List<(Guid parent, Guid child)> _links = new();
        private readonly TreeLayout _layout = new();
        private Guid _rootId;

        public NodeCanvas()
        {
            generateVisualContent += OnGenerateVisualContent;
        }

        public void ShowLayers(InjectionSnapshot snapshot)
        {
            ClearNodes();

            var rootLayer = snapshot.RootLayer;
            _rootId = rootLayer.Id;
            var rootNode = new LayerNode(rootLayer);
            AddNode(rootLayer.Id, rootNode);

            foreach (var layer in snapshot.Layers.Values)
            {
                if (layer == rootLayer) continue;

                AddNode(layer.Id, new LayerNode(layer));
                _links.Add((layer.ParentId, layer.Id));
            }

            // Absolutely positioned children don't affect the canvas size, so wait for the nodes themselves to be measured.
            rootNode.RegisterCallbackOnce<GeometryChangedEvent>(_ => PositionNodes());
        }

        public void ShowMapsForLayer(SnapshotLayer layer, InjectionSnapshot snapshot) { }

        public void ClearNodes()
        {
            foreach (var node in _nodes.Values) node.RemoveFromHierarchy();
            _nodes.Clear();
            _links.Clear();
        }

        public void PositionNodes()
        {
            if (!_nodes.ContainsKey(_rootId)) return;

            var links = _links.FindAll(l => _nodes.ContainsKey(l.parent) && _nodes.ContainsKey(l.child));
            var centers = _layout.Calculate(_rootId, links, id => GetSize(_nodes[id]));

            var canvasSize = _layout.Size + Vector2.one * (CanvasPadding * 2f);
            style.minWidth = canvasSize.x;
            style.minHeight = canvasSize.y;

            var availableWidth = float.IsNaN(layout.width) ? 0 : layout.width;
            var offset = new Vector2((Mathf.Max(canvasSize.x, availableWidth) - _layout.Size.x) / 2f, CanvasPadding);

            foreach (var pair in centers)
            {
                var node = _nodes[pair.Key];
                var topLeft = pair.Value + offset - GetSize(node) / 2f;
                node.style.left = topLeft.x;
                node.style.top = topLeft.y;
            }

            MarkDirtyRepaint();
        }

        private void AddNode(Guid id, BaseNode node)
        {
            node.style.position = Position.Absolute;
            node.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            _nodes.Add(id, node);
            Add(node);
        }

        private void OnGenerateVisualContent(MeshGenerationContext obj)
        {
            var painter = obj.painter2D;

            painter.fillColor = Color.red;
            painter.strokeColor = Color.red;

            foreach (var (parentId, childId) in _links)
            {
                if (!_nodes.TryGetValue(parentId, out var parentNode) || !_nodes.TryGetValue(childId, out var childNode))
                    continue;

                var from = GetCenter(parentNode);
                var to = GetCenter(childNode);

                painter.BeginPath();
                painter.MoveTo(from);
                painter.LineTo(to);
                painter.Stroke();

                DrawArrow(painter, parentNode, childNode, from, to);
            }
        }

        /// <summary>Halfway between the node borders rather than the centers, so it stays in the middle of the visible gap.</summary>
        private static void DrawArrow(Painter2D painter, VisualElement parentNode, VisualElement childNode, Vector2 from, Vector2 to)
        {
            var delta = to - from;
            if (delta.sqrMagnitude < 0.0001f) return;
            var direction = delta.normalized;

            var start = from + direction * GetDistanceToEdge(parentNode, direction);
            var end = to - direction * GetDistanceToEdge(childNode, direction);
            if (Vector2.Dot(end - start, direction) < ArrowLength) return;

            var middle = (start + end) / 2f;
            var tip = middle + direction * (ArrowLength / 2f);
            var arrowBase = middle - direction * (ArrowLength / 2f);
            var side = new Vector2(-direction.y, direction.x) * (ArrowWidth / 2f);

            painter.BeginPath();
            painter.MoveTo(tip);
            painter.LineTo(arrowBase + side);
            painter.LineTo(arrowBase - side);
            painter.ClosePath();
            painter.Fill();
        }

        private static float GetDistanceToEdge(VisualElement node, Vector2 direction)
        {
            var half = GetSize(node) / 2f;
            var tx = Mathf.Abs(direction.x) > 0.0001f ? half.x / Mathf.Abs(direction.x) : float.MaxValue;
            var ty = Mathf.Abs(direction.y) > 0.0001f ? half.y / Mathf.Abs(direction.y) : float.MaxValue;
            return Mathf.Min(tx, ty);
        }

        private static Vector2 GetSize(VisualElement node)
        {
            var size = node.layout.size;
            return new Vector2(float.IsNaN(size.x) ? 0 : size.x, float.IsNaN(size.y) ? 0 : size.y);
        }

        private Vector2 GetCenter(VisualElement node) =>
            node.ChangeCoordinatesTo(this, node.contentRect.center);
    }
}
