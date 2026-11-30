using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterInjectionSystem.Editor.Elements
{
    /// <summary>
    /// Layered tree layout: every depth level gets its own row. Each subtree gets a horizontal slot as wide as its node
    /// or its children side by side, whichever is wider, and each parent is centered above its children.
    /// Slots never share space, so nodes never overlap and links never cross.
    /// </summary>
    internal sealed class TreeLayout
    {
        private readonly Dictionary<Guid, List<Guid>> _children = new();
        private readonly Dictionary<Guid, float> _subtreeWidths = new();
        private readonly List<float> _rowHeights = new();
        private readonly Dictionary<Guid, Vector2> _centers = new();
        private float[] _rowCenters = Array.Empty<float>();
        private Func<Guid, Vector2> _getSize = _ => Vector2.zero;

        public float LevelGap { get; set; } = 50f;
        public float SiblingGap { get; set; } = 16f;

        /// <summary>False: inverted tree, root at the bottom.</summary>
        public bool RootAtTop { get; set; } = true;

        /// <summary>Size of the graph calculated by the last <see cref="Calculate"/>.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>Node centers, relative to the top left corner of the graph.</summary>
        public IReadOnlyDictionary<Guid, Vector2> Calculate(
            Guid rootId, IEnumerable<(Guid parent, Guid child)> links, Func<Guid, Vector2> getSize)
        {
            _children.Clear();
            _subtreeWidths.Clear();
            _rowHeights.Clear();
            _centers.Clear();
            _getSize = getSize;

            foreach (var (parent, child) in links)
            {
                if (!_children.TryGetValue(parent, out var list)) _children[parent] = list = new List<Guid>();
                list.Add(child);
            }

            Measure(rootId, 0);

            _rowCenters = new float[_rowHeights.Count];
            var y = 0f;
            for (var depth = 0; depth < _rowHeights.Count; depth++)
            {
                _rowCenters[depth] = y + _rowHeights[depth] / 2f;
                y += _rowHeights[depth] + LevelGap;
            }

            Size = new Vector2(_subtreeWidths[rootId], y - LevelGap);
            Place(rootId, 0, 0f);

            if (!RootAtTop)
                foreach (var id in new List<Guid>(_centers.Keys))
                    _centers[id] = new Vector2(_centers[id].x, Size.y - _centers[id].y);

            return _centers;
        }

        private float Measure(Guid id, int depth)
        {
            var size = _getSize(id);

            if (_rowHeights.Count <= depth) _rowHeights.Add(0f);
            _rowHeights[depth] = Mathf.Max(_rowHeights[depth], size.y);

            var childrenWidth = 0f;
            if (_children.TryGetValue(id, out var children))
            {
                childrenWidth = SiblingGap * (children.Count - 1);
                foreach (var child in children) childrenWidth += Measure(child, depth + 1);
            }

            var width = Mathf.Max(size.x, childrenWidth);
            _subtreeWidths[id] = width;
            return width;
        }

        private void Place(Guid id, int depth, float left)
        {
            var width = _subtreeWidths[id];
            _centers[id] = new Vector2(left + width / 2f, _rowCenters[depth]);

            if (!_children.TryGetValue(id, out var children)) return;

            var childrenWidth = SiblingGap * (children.Count - 1);
            foreach (var child in children) childrenWidth += _subtreeWidths[child];

            var x = left + (width - childrenWidth) / 2f;
            foreach (var child in children)
            {
                Place(child, depth + 1, x);
                x += _subtreeWidths[child] + SiblingGap;
            }
        }
    }
}
