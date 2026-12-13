using System;
using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Editor.Views.Elements;
using BetterInjectionSystem.Snapshots;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Tabs
{
    /// <summary>
    /// The Injections tab: the injected objects grouped by type (filtered by the search text) on the left. On the right, for the selected object,
    /// every field with what was injected and where it came from: binding, map, the layer the map is on and the layer it was requested from.
    /// </summary>
    internal sealed class InjectionsTab : TreeDetailsTab
    {
        public const string TabLabel = "Injections";
        public new const string UssClassName = "bis-injections-tab";

        private const float InitialTreeWidth = 300;

        private enum ItemKind
        {
            Group,
            Target,
            MoreTargets,
            HandleGroup,
            Handle
        }

        private sealed class Item
        {
            public ItemKind Kind;
            public string Name;
            public string Detail;
            public Type Type;
            public SnapshotInjectedTarget Target;
            public SnapshotInstanceHandle Handle;
            public List<SnapshotInjectedTarget> GroupTargets;
        }

        private InjectionSnapshotQuery _query;
        private string _searchText = string.Empty;
        private readonly List<Item> _items = new();

        //The selected object itself (held weakly) or group type, so the selection survives a refresh, where target ids change
        private WeakReference _selectedTarget;
        private Type _selectedGroupType;

        public InjectionsTab(IInspectorNavigator navigator) : base(TabLabel, navigator, InitialTreeWidth)
        {
            AddToClassList(UssClassName);
            Tree.bindItem = (element, index) =>
            {
                var item = Tree.GetItemDataForIndex<Item>(index);
                ((TreeRow)element).Set(item.Name, item.Detail);
            };
        }

        public override void SetSnapshot(InjectionSnapshotQuery query)
        {
            _query = query;
            Rebuild();
        }

        /// <summary>Filters on <paramref name="text"/>: the type of the object, of a field or of an injected instance, by name or full name.</summary>
        public void SetSearch(string text)
        {
            _searchText = text ?? string.Empty;
            if (_query != null) Rebuild();
        }

        public void SelectTarget(int targetId)
        {
            var query = _query;
            var target = query?.GetTarget(targetId);
            if (query == null || target == null) return;

            //It has to be in the tree, so a search that hides it is cleared first
            if (!query.FindTargets(_searchText).Contains(target)) Navigator.FindType(null);

            _selectedTarget = target.Reference;
            _selectedGroupType = null;
            Rebuild();
        }

        private void Rebuild()
        {
            _items.Clear();
            var roots = new List<TreeViewItemData<Item>>();
            var id = 0;

            var targets = _query.FindTargets(_searchText).ToArray();
            var groups = targets.GroupBy(x => x.TargetType).OrderBy(x => SnapshotTypeNames.Short(x.Key)).ToArray();
            var selectedTarget = _selectedTarget?.Target;
            foreach (var group in groups)
            {
                var groupTargets = group.ToList();
                var groupItem = Add(new Item
                {
                    Kind = ItemKind.Group,
                    Type = group.Key,
                    GroupTargets = groupTargets,
                    Name = SnapshotTypeNames.Short(group.Key),
                    Detail = $"×{groupTargets.Count}"
                });

                //Like the details lists, the tree only lists the first page of a type's objects, plus the selected one (picked from a later page of a
                //list) so it can be selected. The rest are listed, a page at a time, in the details of the type, which the last item opens
                var shown = groupTargets.Take(CappedList.PageSize).ToList();
                var selected = selectedTarget == null ? null : groupTargets.Skip(CappedList.PageSize).FirstOrDefault(x => ReferenceEquals(x.Reference.Target, selectedTarget));
                if (selected != null) shown.Add(selected);

                var children = shown.Select(target => new TreeViewItemData<Item>(++id, Add(new Item
                {
                    Kind = ItemKind.Target,
                    Target = target,
                    Type = target.TargetType,
                    Name = $"#{target.Id}",
                    Detail = $"on {_query.LayerName(target.LayerId)}"
                }))).ToList();
                if (groupTargets.Count > shown.Count)
                    children.Add(new TreeViewItemData<Item>(++id, Add(new Item
                    {
                        Kind = ItemKind.MoreTargets,
                        Type = group.Key,
                        GroupTargets = groupTargets,
                        Name = $"+ {groupTargets.Count - shown.Count} more",
                        Detail = "select to list them all"
                    })));
                roots.Add(new TreeViewItemData<Item>(++id, groupItem, children));
            }

            var handles = _query.Snapshot.InstanceHandles.Where(x => SnapshotTypeNames.Matches(x.RequestedType, _searchText)).ToArray();
            if (handles.Length > 0)
            {
                var handleItems = handles.Take(CappedList.PageSize).Select(handle => new TreeViewItemData<Item>(++id, Add(new Item
                {
                    Kind = ItemKind.Handle,
                    Handle = handle,
                    Type = handle.RequestedType,
                    Name = SnapshotTypeNames.Short(handle.RequestedType),
                    Detail = $"on {_query.LayerName(handle.RequestingLayerId)}"
                }))).ToList();
                roots.Add(new TreeViewItemData<Item>(++id, Add(new Item { Kind = ItemKind.HandleGroup, Name = "ResolveHandle handles", Detail = $"×{handles.Length}" }),
                    handleItems));
            }

            Summary.text = string.IsNullOrWhiteSpace(_searchText)
                ? $"{InspectorText.Plural(targets.Length, "injected object")}, {InspectorText.Plural(_query.Snapshot.InstanceHandles.Count, "handle")}"
                : $"{InspectorText.Plural(targets.Length, "object")} and {InspectorText.Plural(handles.Length, "handle")} match \"{_searchText}\"";

            Tree.SetRootItems(roots);
            Tree.Rebuild();
            RestoreSelection(roots);
        }

        private Item Add(Item item)
        {
            _items.Add(item);
            return item;
        }

        private void RestoreSelection(List<TreeViewItemData<Item>> roots)
        {
            var selectedTarget = _selectedTarget?.Target;
            foreach (var group in roots)
            {
                if (selectedTarget == null && group.data.Kind == ItemKind.Group && group.data.Type == _selectedGroupType)
                {
                    SelectFromCode(group.id);
                    ShowGroup(group.data);
                    return;
                }

                if (selectedTarget == null) continue;
                foreach (var child in group.children)
                {
                    if (child.data.Kind != ItemKind.Target || !ReferenceEquals(child.data.Target.Reference.Target, selectedTarget)) continue;

                    Tree.ExpandItem(group.id);
                    SelectFromCode(child.id);
                    Tree.ScrollToItemById(child.id);
                    ShowTarget(child.data.Target);
                    return;
                }
            }

            ShowOverview();
        }

        protected override void OnItemSelected(int index)
        {
            var item = Tree.GetItemDataForIndex<Item>(index);
            switch (item.Kind)
            {
                case ItemKind.Target:
                    _selectedTarget = item.Target.Reference;
                    _selectedGroupType = null;
                    ShowTarget(item.Target);
                    break;
                case ItemKind.Group:
                case ItemKind.MoreTargets:
                    _selectedTarget = null;
                    _selectedGroupType = item.Type;
                    ShowGroup(item);
                    break;
                case ItemKind.Handle:
                    _selectedTarget = null;
                    _selectedGroupType = null;
                    ShowHandle(item.Handle);
                    break;
                default:
                    _selectedTarget = null;
                    _selectedGroupType = null;
                    ShowOverview();
                    break;
            }
        }

        private void ShowOverview()
        {
            Details.Clear();
            if (!_query.Snapshot.HasRoot)
            {
                Details.Add(new MessageBox("There is no root layer yet, so nothing has been injected."));
                return;
            }

            Details.Add(new MessageBox(_query.Snapshot.InjectedTargets.Count == 0
                ? "Nothing is injected right now. Objects show up here once they are injected with Injector.Inject or DeferInjection."
                : "Select an object on the left to see every injected field: what was injected, which binding and map supplied it, the layer that map is " +
                  "registered on and the layer the injection asked. Type in the search field to find everything that involves a type."));
        }

        private void ShowGroup(Item group)
        {
            Details.Clear();
            Details.Add(new TitleLabel(SnapshotTypeNames.Short(group.Type)));
            Details.Add(new MutedLabel(SnapshotTypeNames.Full(group.Type)));

            var byLayer = group.GroupTargets.GroupBy(x => x.LayerId).ToArray();
            var section = new Section($"{InspectorText.Plural(group.GroupTargets.Count, "injected object")} on {InspectorText.Plural(byLayer.Length, "layer")}");
            Details.Add(section);
            section.Add(CappedList.Create(group.GroupTargets, target => new Line(
                new LinkButton($"#{target.Id}", () => Navigator.ShowTarget(target.Id)),
                new MutedLabel("on"),
                new LayerLink(target.LayerId, _query, Navigator),
                new MutedLabel(target.WasDeferred ? "deferred" : string.Empty)), Pages, "group/" + SnapshotTypeNames.Full(group.Type)));
        }

        private void ShowTarget(SnapshotInjectedTarget target)
        {
            Details.Clear();
            Details.Add(new TitleLabel($"{SnapshotTypeNames.Short(target.TargetType)}  #{target.Id}"));
            Details.Add(new MutedLabel(SnapshotTypeNames.Full(target.TargetType)));

            var injectedOn = new Line(new LayerLink(target.LayerId, _query, Navigator));
            if (target.WasDeferred) injectedOn.Add(new Chip("DeferInjection", ChipKind.Info, "Injected by DeferInjection once its bindings were registered"));
            Details.Add(new CaptionRow("Injected on", injectedOn));

            var actions = UnityObjectActions.Create(target.Reference);
            if (actions != null) Details.Add(new CaptionRow("Object", actions));

            foreach (var field in target.Fields) Details.Add(FieldCard(target, field));
        }

        private VisualElement FieldCard(SnapshotInjectedTarget target, SnapshotInjectedField field)
        {
            var card = new Card();
            var header = new Line(new TitleLabel(field.FieldName), new TypeLink(field.RequestedType, Navigator));
            if (field.DeclaringType != target.TargetType) header.Add(new MutedLabel($"declared in {SnapshotTypeNames.Short(field.DeclaringType)}"));
            if (field.IsLegacy)
                header.Add(new Chip(InspectorText.AttributeName(field.LegacyAttribute), ChipKind.Warning,
                    $"Injected because it is marked {SnapshotTypeNames.Full(field.LegacyAttribute)}, a legacy attribute of the fallback resolver. " +
                    "Mark it [Inject]: once the fallback resolver is unregistered it is no longer injected."));
            card.Add(header);

            if (field.IsFallback) AddFallbackProvenance(card, field);
            else AddBindingProvenance(card, field);

            AddInstance(card, field);
            AddCurrentResolution(card, target, field);
            return card;
        }

        private void AddBindingProvenance(VisualElement card, SnapshotInjectedField field)
        {
            if (!_query.Snapshot.Bindings.TryGetValue(field.BindingId, out var binding))
            {
                card.Add(new MessageBox("The binding that supplied this field is no longer registered.", HelpBoxMessageType.Warning));
                return;
            }

            var bindingLine = new Line(new LifetimeChip(binding), new TypeLink(binding.InstanceType, Navigator));
            if (binding.InstanceType != field.RequestedType)
                bindingLine.Add(new MutedLabel($"resolved as {SnapshotTypeNames.Short(field.RequestedType)} through its alias ({InspectorText.DescribeAliases(binding)})"));
            card.Add(new CaptionRow("Binding", bindingLine));

            if (_query.Snapshot.Maps.TryGetValue(field.MapId, out var map))
                card.Add(new CaptionRow("Map", new TextLabel(SnapshotTypeNames.Short(map.MapType))));

            var registeredOn = new Line(new LayerLink(field.OwnerLayerId, _query, Navigator));
            if (field.OwnerLayerId != field.RequestingLayerId)
                registeredOn.Add(new Chip("inherited", ChipKind.Info, "The map is registered on an ancestor of the layer the injection asked"));
            card.Add(new CaptionRow("Registered on", registeredOn));
            card.Add(new CaptionRow("Requested from", new LayerLink(field.RequestingLayerId, _query, Navigator)));
        }

        private void AddFallbackProvenance(VisualElement card, SnapshotInjectedField field)
        {
            var resolver = _query.Snapshot.Fallback.ResolverType;
            card.Add(new CaptionRow("Supplied by", new Line(
                new Chip("fallback resolver", ChipKind.Fallback),
                new TextLabel(resolver == null ? "(no longer registered)" : SnapshotTypeNames.Short(resolver)))));
            card.Add(new CaptionRow("Requested from", new LayerLink(field.RequestingLayerId, _query, Navigator)));

            card.Add(_query.HasBindingAnywhere(field.RequestedType)
                ? new MessageBox("A layer binds this type, but it keeps coming from the fallback resolver because it went through it before. " +
                                   "The binding is used once the fallback resolver is unregistered or stops resolving it.")
                : new MessageBox("No layer binds this type yet. Add a binding for it to migrate away from the fallback resolver.", HelpBoxMessageType.Warning));
        }

        private void AddInstance(VisualElement card, SnapshotInjectedField field)
        {
            var instance = _query.GetInstance(field.CurrentInstanceKey);
            var line = new Line();
            if (instance == null)
            {
                line.Add(new MutedLabel("null"));
            }
            else
            {
                line.Add(new TextLabel($"#{instance.Key} {SnapshotTypeNames.Short(instance.Type)}"));
                var uses = _query.InstanceUseCount(instance.Key);
                if (uses > 1) line.Add(new Chip($"shared by {uses} fields and handles", ChipKind.Info, "The same object is injected elsewhere too, recognizable by its #number"));
                var actions = UnityObjectActions.Create(instance.Reference);
                if (actions != null) line.Add(actions);
            }

            card.Add(new CaptionRow("Instance", line));

            if (!field.Reassigned) return;
            var injected = _query.GetInstance(field.InjectedInstanceKey);
            var injectedText = injected == null ? "null" : $"#{injected.Key} {SnapshotTypeNames.Short(injected.Type)}";
            card.Add(new MessageBox($"This field was changed after the injection, it was injected with {injectedText}. [Inject] fields should be readonly.",
                HelpBoxMessageType.Warning));
        }

        private void AddCurrentResolution(VisualElement card, SnapshotInjectedTarget target, SnapshotInjectedField field)
        {
            var resolution = _query.ExplainResolution(target.LayerId, field.RequestedType);
            var sameAsInjected = (resolution.Kind == SnapshotResolutionKind.Binding && resolution.Winner?.Id == field.BindingId) ||
                                 (resolution.Kind == SnapshotResolutionKind.Fallback && field.IsFallback);

            var line = new Line();
            var winner = resolution.Winner;
            switch (resolution.Kind)
            {
                case SnapshotResolutionKind.Binding when winner != null:
                    line.Add(new LifetimeChip(winner));
                    line.Add(new TextLabel(SnapshotTypeNames.Short(winner.InstanceType)));
                    line.Add(new MutedLabel("from"));
                    line.Add(new LayerLink(winner.OwnerLayerId, _query, Navigator));
                    break;
                case SnapshotResolutionKind.Fallback:
                case SnapshotResolutionKind.FallbackIfItCanResolve:
                    line.Add(new Chip("fallback resolver", ChipKind.Fallback));
                    break;
                default:
                    line.Add(new Chip("nothing", ChipKind.Warning, "Injecting it again now would fail"));
                    break;
            }

            line.Add(sameAsInjected
                ? new Chip("same as injected", ChipKind.Ok)
                : new Chip("differs from what was injected", ChipKind.Warning,
                    "The registrations changed since this field was injected. The field keeps what it was injected with."));
            card.Add(new CaptionRow("Resolves now", line));

            if (resolution.Shadowed.Count == 0) return;
            var shadowed = new Line();
            foreach (var binding in resolution.Shadowed.Take(10))
            {
                shadowed.Add(new TextLabel(SnapshotTypeNames.Short(binding.InstanceType)));
                shadowed.Add(new MutedLabel("on"));
                shadowed.Add(new LayerLink(binding.OwnerLayerId, _query, Navigator));
            }

            card.Add(new CaptionRow("Also bound by", shadowed));
        }

        private void ShowHandle(SnapshotInstanceHandle handle)
        {
            Details.Clear();
            Details.Add(new TitleLabel($"ResolveHandle<{SnapshotTypeNames.Short(handle.RequestedType)}>"));
            Details.Add(new CaptionRow("Requested from", new LayerLink(handle.RequestingLayerId, _query, Navigator)));

            if (handle.IsFallback)
            {
                Details.Add(new CaptionRow("Supplied by", new Chip("fallback resolver", ChipKind.Fallback)));
            }
            else if (_query.Snapshot.Bindings.TryGetValue(handle.BindingId, out var binding))
            {
                Details.Add(new CaptionRow("Binding", new Line(new LifetimeChip(binding), new TypeLink(binding.InstanceType, Navigator))));
                if (_query.Snapshot.Maps.TryGetValue(handle.MapId, out var map)) Details.Add(new CaptionRow("Map", SnapshotTypeNames.Short(map.MapType)));
                Details.Add(new CaptionRow("Registered on", new LayerLink(handle.OwnerLayerId, _query, Navigator)));
            }

            var instance = _query.GetInstance(handle.InstanceKey);
            Details.Add(new CaptionRow("Instance", instance == null
                ? new MutedLabel("not created yet, the handle creates it on the first GetInstance()")
                : new TextLabel($"#{instance.Key} {SnapshotTypeNames.Short(instance.Type)}")));
        }
    }
}
