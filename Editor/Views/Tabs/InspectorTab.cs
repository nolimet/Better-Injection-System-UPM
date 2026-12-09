using UnityEngine.UIElements;
using BetterInjectionSystem.Snapshots;

namespace BetterInjectionSystem.Editor.Views.Tabs
{
    /// <summary>One tab of the inspector window. It builds its own content and redraws it from every new snapshot.</summary>
    internal abstract class InspectorTab : Tab
    {
        public const string UssClassName = "bis-tab";

        /// <summary>The scrolling pane that shows the details of what is selected.</summary>
        public const string DetailsUssClassName = "bis-details";

        protected readonly IInspectorNavigator Navigator;

        protected InspectorTab(string label, IInspectorNavigator navigator) : base(label)
        {
            Navigator = navigator;
            AddToClassList(UssClassName);
        }

        public abstract void SetSnapshot(InjectionSnapshotQuery query);
    }
}
