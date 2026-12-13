using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Editor.Views.Elements;
using BetterInjectionSystem.Snapshots;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Tabs
{
    /// <summary>
    /// The Layers tab: the layer tree on the left, the selected layer on the right with its maps and bindings, what it overrides from its ancestors,
    /// every type it resolves and where that comes from, its pending deferred injections and the objects injected on it.
    /// </summary>
    internal sealed class LayersTab : TreeDetailsTab
    {
        public const string TabLabel = "Layers";
        public new const string UssClassName = "bis-layers-tab";

        private const float InitialTreeWidth = 260;

        //Tree item ids stay the same for a layer across snapshots, so the selection and expanded state survive a refresh
        private readonly Dictionary<Guid, int> _itemIds = new();
        private InjectionSnapshotQuery _query;
        private Guid _selectedLayerId;
        private bool _expandedOnce;

        public Guid SelectedLayerId => _selectedLayerId;

        public LayersTab(IInspectorNavigator navigator) : base(TabLabel, navigator, InitialTreeWidth)
        {
            AddToClassList(UssClassName);
            Tree.bindItem = BindTreeItem;
        }

        public override void SetSnapshot(InjectionSnapshotQuery query)
        {
            _query = query;
            Summary.text = query.Snapshot.HasRoot
                ? $"{InspectorText.Plural(query.Snapshot.Layers.Count, "layer")} · {InspectorText.Plural(query.Snapshot.Maps.Count, "map")} · {InspectorText.Plural(query.Snapshot.InjectedTargets.Count, "injected object")}"
                : "No root layer yet. Enter Play Mode or use Test data in the toolbar.";
            Tree.SetRootItems(query.Snapshot.HasRoot ? new List<TreeViewItemData<Guid>> { CreateItem(query.Snapshot.RootLayerId) } : new List<TreeViewItemData<Guid>>());
            Tree.Rebuild();

            if (!_expandedOnce && query.Snapshot.HasRoot)
            {
                Tree.ExpandAll();
                _expandedOnce = true;
            }

            //Keep the selected layer, fall back to the root when it was released
            if (_selectedLayerId == Guid.Empty || !query.Snapshot.Layers.ContainsKey(_selectedLayerId)) _selectedLayerId = query.Snapshot.RootLayerId;
            if (_itemIds.TryGetValue(_selectedLayerId, out var id)) SelectFromCode(id);
            ShowDetails();
        }

        /// <summary>Selects <paramref name="layerId"/>, expanding its ancestors and scrolling it into view.</summary>
        public void Select(Guid layerId)
        {
            _selectedLayerId = layerId;
            if (_query == null || !_itemIds.TryGetValue(layerId, out var id)) return;

            foreach (var ancestor in _query.PathToRoot(layerId).Skip(1))
                if (_itemIds.TryGetValue(ancestor.Id, out var ancestorId))
                    Tree.ExpandItem(ancestorId);

            SelectFromCode(id);
            Tree.ScrollToItemById(id);
            ShowDetails();
        }

        /// <summary>Selects the first layer with <paramref name="name"/>, used to restore the selection after a domain reload.</summary>
        public void SelectByName(string name)
        {
            if (_query == null || string.IsNullOrEmpty(name)) return;
            var layer = _query.Snapshot.Layers.Values.FirstOrDefault(x => x.DisplayName == name);
            if (layer != null) Select(layer.Id);
        }

        private TreeViewItemData<Guid> CreateItem(Guid layerId)
        {
            var layer = _query.Snapshot.Layers[layerId];
            var children = layer.ChildIds.Where(_query.Snapshot.Layers.ContainsKey).Select(CreateItem).ToList();
            return new TreeViewItemData<Guid>(GetItemId(layerId), layerId, children);
        }

        private int GetItemId(Guid layerId)
        {
            if (!_itemIds.TryGetValue(layerId, out var id)) _itemIds[layerId] = id = _itemIds.Count + 1;
            return id;
        }

        private void BindTreeItem(VisualElement element, int index)
        {
            var layerId = Tree.GetItemDataForIndex<Guid>(index);
            if (!_query.Snapshot.Layers.TryGetValue(layerId, out var layer)) return;

            var targets = _query.TargetsOnLayer(layerId).Count();
            ((TreeRow)element).Set(layer.DisplayName, $"{InspectorText.Plural(layer.MapIds.Count, "map")} · {InspectorText.Plural(targets, "target")}");
        }

        protected override void OnItemSelected(int index)
        {
            _selectedLayerId = Tree.GetItemDataForIndex<Guid>(index);
            ShowDetails();
        }

        private void ShowDetails()
        {
            Details.Clear();
            if (_query == null) return;

            if (!_query.Snapshot.HasRoot)
            {
                Details.Add(new MessageBox("There is no root layer yet. It is created the first time InjectionLayerManager.GetRootLayer() is called, " +
                                              "usually when entering Play Mode. Use Create Test Data in the toolbar to try the inspector."));
                return;
            }

            if (!_query.Snapshot.Layers.TryGetValue(_selectedLayerId, out var layer)) return;

            AddHeader(layer);
            AddMaps(layer);
            AddOverrides(layer);
            AddResolvedTypes(layer);
            AddPending(layer);
            AddTargets(layer);
            AddInstanceHandles(layer);
        }

        private void AddHeader(SnapshotLayer layer)
        {
            Details.Add(new TitleLabel(layer.DisplayName));

            //Root first, so it reads like a path
            var path = new Line();
            var ancestors = _query.PathToRoot(layer.Id).Reverse().ToArray();
            for (var i = 0; i < ancestors.Length; i++)
            {
                if (i > 0) path.Add(new MutedLabel("›"));
                var ancestor = ancestors[i];
                path.Add(i == ancestors.Length - 1 ? new TextLabel(ancestor.DisplayName) : new LinkButton(ancestor.DisplayName, () => Navigator.ShowLayer(ancestor.Id)));
            }

            Details.Add(new CaptionRow("Path", path));

            var children = new Line();
            foreach (var childId in layer.ChildIds) children.Add(new LayerLink(childId, _query, Navigator));
            if (layer.ChildIds.Count == 0) children.Add(new MutedLabel("none"));
            Details.Add(new CaptionRow("Child layers", children));
        }

        private void AddMaps(SnapshotLayer layer)
        {
            var section = new Section($"Maps registered on this layer ({layer.MapIds.Count})");
            Details.Add(section);
            if (layer.MapIds.Count == 0)
            {
                section.Add(new MutedLabel("No maps. This layer only resolves what its ancestors bind."));
                return;
            }

            foreach (var mapId in layer.MapIds)
            {
                if (!_query.Snapshot.Maps.TryGetValue(mapId, out var map)) continue;

                var mapFoldout = new Section(
                    $"{SnapshotTypeNames.Short(map.MapType)}  ·  {InspectorText.Plural(map.BindingIds.Count, "binding")}  ·  {InspectorText.Plural(map.InjectedFieldCount, "injected field")}" +
                    $"  ·  {InspectorText.Plural(map.InstanceHandleCount, "handle")}");
                mapFoldout.tooltip = SnapshotTypeNames.Full(map.MapType);
                section.Add(mapFoldout);

                foreach (var bindingId in map.BindingIds)
                    if (_query.Snapshot.Bindings.TryGetValue(bindingId, out var binding))
                        mapFoldout.Add(BindingRow(binding));
            }
        }

        private VisualElement BindingRow(SnapshotBinding binding)
        {
            var line = new Line(new LifetimeChip(binding), new TypeLink(binding.InstanceType, Navigator));

            var aliases = InspectorText.DescribeAliases(binding);
            if (aliases.Length > 0) line.Add(new MutedLabel(aliases));

            var state = InspectorText.DescribeInstanceState(binding, _query);
            if (state.Length > 0) line.Add(new MutedLabel("— " + state));

            var fields = _query.FieldsFromBinding(binding.Id).Count();
            if (fields > 0) line.Add(new Chip($"injected into {InspectorText.Plural(fields, "field")}", ChipKind.Ok));
            return line;
        }

        private void AddOverrides(SnapshotLayer layer)
        {
            var overrides = _query.LayerOverrides(layer.Id);
            if (overrides.Count == 0) return;

            var section = new Section($"Overrides from ancestor layers ({overrides.Count})");
            section.Add(new MutedLabel("Types this layer binds itself that an ancestor also binds. On this layer and below, this layer's binding wins."));
            Details.Add(section);

            section.Add(CappedList.Create(overrides, entry => new Line(
                new TypeLink(entry.Type, Navigator),
                new MutedLabel("→ here"),
                new LifetimeChip(entry.Binding),
                new TextLabel(SnapshotTypeNames.Short(entry.Binding.InstanceType)),
                new MutedLabel("overrides"),
                new LifetimeChip(entry.Overridden),
                new TextLabel(SnapshotTypeNames.Short(entry.Overridden.InstanceType)),
                new MutedLabel("from"),
                new LayerLink(entry.Overridden.OwnerLayerId, _query, Navigator)), Pages, $"overrides/{layer.Id}"));
        }

        private void AddResolvedTypes(SnapshotLayer layer)
        {
            var section = new Section($"Types this layer resolves ({layer.ResolvedTypes.Count})", layer.ResolvedTypes.Count <= 30);
            section.Add(new MutedLabel("Every type an injection on this layer can ask for, the binding that supplies it and the layer that binding comes from."));
            Details.Add(section);

            var fallbackTypes = new HashSet<Type>(_query.Snapshot.Fallback.ResolvedTypes.Select(x => x.Type));
            section.Add(CappedList.Create(layer.ResolvedTypes, entry =>
            {
                var line = new Line(new TypeLink(entry.Type, Navigator));
                if (_query.Snapshot.Bindings.TryGetValue(entry.BindingId, out var binding))
                {
                    line.Add(new MutedLabel("→"));
                    line.Add(new LifetimeChip(binding));
                    if (binding.InstanceType != entry.Type) line.Add(new TextLabel(SnapshotTypeNames.Short(binding.InstanceType)));
                }

                if (entry.OwnerLayerId == layer.Id)
                {
                    line.Add(new Chip("own", ChipKind.Ok, "Bound by a map on this layer"));
                }
                else
                {
                    line.Add(new MutedLabel("inherited from"));
                    line.Add(new LayerLink(entry.OwnerLayerId, _query, Navigator));
                }

                if (fallbackTypes.Contains(entry.Type))
                    line.Add(new Chip("served by fallback", ChipKind.Fallback, "It went through the fallback resolver before, so the fallback resolver keeps supplying it while it is registered."));
                return line;
            }, Pages, $"resolved/{layer.Id}", "Nothing: no map on this layer or its ancestors binds anything."));
        }

        private void AddPending(SnapshotLayer layer)
        {
            var pending = _query.Snapshot.PendingInjections.Where(x => x.LayerId == layer.Id).ToArray();
            if (pending.Length == 0) return;

            var section = new Section($"Waiting deferred injections ({pending.Length})");
            Details.Add(section);
            section.Add(CappedList.Create(pending, entry =>
            {
                var line = new Line(new TypeLink(entry.TargetType, Navigator), new MutedLabel("waits for"));
                foreach (var type in entry.MissingTypes) line.Add(new Chip(SnapshotTypeNames.Short(type), ChipKind.Warning, SnapshotTypeNames.Full(type)));
                if (entry.MissingTypes.Count == 0) line.Add(new MutedLabel("nothing the layer is missing; the fallback resolver may have to supply it"));
                return line;
            }, Pages, $"pending/{layer.Id}"));
        }

        private void AddTargets(SnapshotLayer layer)
        {
            var groups = _query.TargetsOnLayer(layer.Id).GroupBy(x => x.TargetType).OrderBy(x => SnapshotTypeNames.Short(x.Key)).ToArray();
            var section = new Section($"Objects injected on this layer ({groups.Sum(x => x.Count())})");
            Details.Add(section);

            section.Add(CappedList.Create(groups, group => new Line(
                new LinkButton($"{SnapshotTypeNames.Short(group.Key)}  ×{group.Count()}", () => Navigator.ShowTarget(group.First().Id), SnapshotTypeNames.Full(group.Key)),
                new MutedLabel(InspectorText.Plural(group.First().Fields.Count, "field"))), Pages, $"targets/{layer.Id}", "None."));
        }

        private void AddInstanceHandles(SnapshotLayer layer)
        {
            var handles = _query.Snapshot.InstanceHandles.Where(x => x.RequestingLayerId == layer.Id).ToArray();
            if (handles.Length == 0) return;

            var section = new Section($"ResolveHandle handles on this layer ({handles.Length})", false);
            Details.Add(section);
            section.Add(CappedList.Create(handles, handle => new Line(
                new TypeLink(handle.RequestedType, Navigator),
                handle.IsFallback ? new Chip("fallback", ChipKind.Fallback) : new LifetimeChip(handle.BindType),
                new MutedLabel(handle.IsResolved ? "instance created" : "GetInstance not called yet")), Pages, $"handles/{layer.Id}"));
        }
    }
}
