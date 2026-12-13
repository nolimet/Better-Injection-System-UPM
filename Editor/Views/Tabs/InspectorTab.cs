using BetterInjectionSystem.Editor.Views.Elements;
using BetterInjectionSystem.Snapshots;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Tabs
{
    /// <summary>One tab of the inspector window. It builds its own content and redraws it from every new snapshot.</summary>
    internal abstract class InspectorTab : Tab
    {
        public const string UssClassName = "bis-tab";

        /// <summary>The scrolling pane that shows the details of what is selected.</summary>
        public const string DetailsUssClassName = "bis-details";

        protected readonly IInspectorNavigator Navigator;

        /// <summary>How many rows each of this tab's <see cref="CappedList"/>s shows, kept across snapshots.</summary>
        protected readonly ListPages Pages = new();

        protected InspectorTab(string label, IInspectorNavigator navigator) : base(label)
        {
            Navigator = navigator;
            AddToClassList(UssClassName);
        }

        public abstract void SetSnapshot(InjectionSnapshotQuery query);
    }
}
