using System.Linq;
using BetterInjectionSystem.Editor.Views.Elements;
using BetterInjectionSystem.Snapshots;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Tabs
{
    /// <summary>
    /// The Fallback tab: which fallback ("legacy") resolver is registered, every type that went through it, on which layers, what it injected,
    /// and per type what is left to do to stop depending on it. Meant to help migrate from an old injection system.
    /// </summary>
    internal sealed class FallbackTab : InspectorTab
    {
        public const string TabLabel = "Fallback resolver";
        public new const string UssClassName = "bis-fallback-tab";

        private readonly ScrollView _content;

        public FallbackTab(IInspectorNavigator navigator) : base(TabLabel, navigator)
        {
            AddToClassList(UssClassName);
            Add(_content = new ScrollView(ScrollViewMode.Vertical));
            _content.AddToClassList(DetailsUssClassName);
        }

        public override void SetSnapshot(InjectionSnapshotQuery query)
        {
            _content.Clear();
            var fallback = query.Snapshot.Fallback;
            if (!fallback.IsRegistered)
            {
                _content.Add(new TitleLabel("No fallback resolver"));
                _content.Add(new MessageBox("No fallback resolver is registered. Register one with Injector.RegisterFallbackResolver to let an old injection system " +
                                              "supply the types no layer binds yet; this tab then shows what goes through it."));
                return;
            }

            _content.Add(new TitleLabel($"Fallback resolver: {SnapshotTypeNames.Short(fallback.ResolverType)}"));
            _content.Add(new MutedLabel(SnapshotTypeNames.Full(fallback.ResolverType)));

            var unbound = fallback.ResolvedTypes.Count(x => !query.HasBindingAnywhere(x.Type));
            var fields = query.Snapshot.InjectedTargets.Sum(x => x.Fields.Count(f => f.IsFallback));
            var handles = query.Snapshot.InstanceHandles.Count(x => x.IsFallback);
            _content.Add(new CaptionRow("Supplies", $"{InspectorText.Plural(fallback.ResolvedTypes.Count, "type")} to {InspectorText.Plural(fields, "injected field")} " +
                                                     $"and {InspectorText.Plural(handles, "handle")}"));

            if (fallback.LegacyInjectAttributes.Count > 0)
            {
                var attributes = new Line();
                foreach (var attribute in fallback.LegacyInjectAttributes)
                    attributes.Add(new Chip(InspectorText.AttributeName(attribute), ChipKind.Fallback, SnapshotTypeNames.Full(attribute)));
                _content.Add(new CaptionRow("Injects fields marked", attributes));
            }

            if (fallback.ResolvedTypes.Count == 0) _content.Add(new MessageBox("Nothing has been resolved through it yet."));
            else
                _content.Add(unbound == 0
                    ? new MessageBox("Every type it supplies is bound by a layer as well. Once the fallback resolver is unregistered, those bindings take over.")
                    : new MessageBox($"{InspectorText.Plural(unbound, "type")} still {(unbound == 1 ? "has" : "have")} no binding on any layer. Bind them in a map to migrate them " +
                                     "away from the fallback resolver.", HelpBoxMessageType.Warning));

            foreach (var type in fallback.ResolvedTypes) _content.Add(TypeSection(query, type));

            if (fallback.LegacyInjectAttributes.Count > 0) _content.Add(LegacyFieldsSection(query, fallback));
        }

        /// <summary>The fields injected because of a legacy attribute instead of <c>[Inject]</c>: they stop being injected once the fallback resolver is unregistered.</summary>
        private VisualElement LegacyFieldsSection(InjectionSnapshotQuery query, SnapshotFallback fallback)
        {
            var section = new Section($"Fields marked with a legacy attribute  ·  {fallback.LegacyFields.Count}");
            if (fallback.LegacyFields.Count == 0)
            {
                section.Add(new MessageBox("No field has been injected because of a legacy attribute yet."));
                return section;
            }

            section.Add(new MessageBox($"{InspectorText.Plural(fallback.LegacyFields.Count, "field")} {(fallback.LegacyFields.Count == 1 ? "is" : "are")} only injected because of " +
                                       "a legacy attribute. Mark them [Inject]: once the fallback resolver is unregistered they are no longer injected.",
                HelpBoxMessageType.Warning));
            section.Add(CappedList.Create(fallback.LegacyFields, field => new Line(
                new TypeLink(field.DeclaringType, Navigator),
                new TextLabel("." + field.FieldName),
                new Chip(InspectorText.AttributeName(field.Attribute), ChipKind.Warning, $"Marked {SnapshotTypeNames.Full(field.Attribute)} instead of [Inject]"),
                new MutedLabel($"{SnapshotTypeNames.Short(field.FieldType)}, {InspectorText.Plural(query.LegacyFieldInjections(field).Count(), "injected object")}")),
                Pages, "legacy-fields"));
            return section;
        }

        private VisualElement TypeSection(InjectionSnapshotQuery query, SnapshotFallbackType entry)
        {
            var fields = query.FallbackFields(entry.Type).ToArray();
            var handles = query.FallbackHandles(entry.Type).ToArray();
            var providers = query.FindProviders(entry.Type).ToArray();

            var section = new Section($"{SnapshotTypeNames.Short(entry.Type)}  ·  {InspectorText.Plural(fields.Length, "field")}  ·  {InspectorText.Plural(handles.Length, "handle")}",
                false);
            section.tooltip = SnapshotTypeNames.Full(entry.Type);

            var status = new Line(new TypeLink(entry.Type, Navigator));
            if (providers.Length == 0) status.Add(new Chip("no binding yet", ChipKind.Warning, "No layer binds this type, only the fallback resolver supplies it"));
            else
                status.Add(new Chip("bound, still served by the fallback", ChipKind.Fallback,
                    "A layer binds it, but it went through the fallback resolver before, so it keeps doing so while the fallback resolver is registered and can resolve it"));
            if (entry.SkippedLayerBinding)
                status.Add(new Chip("skipped a layer binding", ChipKind.Info, "It was resolved through the fallback resolver on a layer that binds it (the warning about this was logged)"));
            section.Add(status);

            var layers = new Line();
            foreach (var layerId in entry.LayerIds) layers.Add(new LayerLink(layerId, query, Navigator));
            section.Add(new CaptionRow("Resolved on", layers));

            if (providers.Length > 0)
            {
                var bound = new Line();
                foreach (var binding in providers.Take(10))
                {
                    bound.Add(new LifetimeChip(binding));
                    bound.Add(new TextLabel(SnapshotTypeNames.Short(binding.InstanceType)));
                    bound.Add(new MutedLabel("on"));
                    bound.Add(new LayerLink(binding.OwnerLayerId, query, Navigator));
                }

                section.Add(new CaptionRow("Bound by", bound));
            }

            section.Add(new CaptionRow("Next step", new TextLabel(NextStep(providers.Length > 0))));

            var targets = fields.Select(x => x.TargetId).Distinct().Select(query.GetTarget).Where(x => x != null).ToArray();
            if (targets.Length > 0) section.Add(new CaptionRow("Injected into", InspectorText.Plural(targets.Length, "object")));
            section.Add(CappedList.Create(targets, target => new Line(
                new LinkButton($"{SnapshotTypeNames.Short(target.TargetType)} #{target.Id}", () => Navigator.ShowTarget(target.Id)),
                new MutedLabel("on"),
                new LayerLink(target.LayerId, query, Navigator)), Pages, "targets/" + SnapshotTypeNames.Full(entry.Type)));
            return section;
        }

        private static string NextStep(bool isBound) =>
            isBound
                ? "The binding is ready. It is used once the fallback resolver is unregistered or no longer resolves this type; until then the fallback keeps supplying it."
                : "Bind it in a map on the layers it is resolved on (or an ancestor of them). It keeps coming from the fallback resolver until that is unregistered or stops resolving it.";
    }
}
