using System;
using BetterInjectionSystem.Snapshots;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>The name of a layer that opens it in the Layers tab when clicked. A layer that has been released shows "(released layer)" and does nothing.</summary>
    internal class LayerLink : LinkButton
    {
        public new const string UssClassName = "bis-layer-link";
        public const string ReleasedUssClassName = UssClassName + "--released";

        public LayerLink(Guid layerId, InjectionSnapshotQuery query, IInspectorNavigator navigator)
            : base(IsReleased(layerId, query) ? "(released layer)" : query.LayerName(layerId), () => navigator.ShowLayer(layerId), "Show this layer")
        {
            AddToClassList(UssClassName);
            if (!IsReleased(layerId, query)) return;

            AddToClassList(ReleasedUssClassName);
            tooltip = "This layer has been released";
            SetEnabled(false);
        }

        private static bool IsReleased(Guid layerId, InjectionSnapshotQuery query) => !query.Snapshot.Layers.ContainsKey(layerId);
    }
}
