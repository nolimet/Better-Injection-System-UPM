using System.Collections.Generic;
using System.Linq;
using BetterInjectionSystem.Editor.Views.Elements;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Tabs
{
    /// <summary>A tab with a summary and a tree on the left and the details of the selected tree item on the right.</summary>
    internal abstract class TreeDetailsTab : InspectorTab
    {
        public const string SplitUssClassName = "bis-split";
        public const string TreePaneUssClassName = SplitUssClassName + "__tree-pane";
        public const string SummaryUssClassName = SplitUssClassName + "__summary";
        public const string TreeUssClassName = SplitUssClassName + "__tree";

        private const int TreeItemHeight = 20;

        protected readonly MutedLabel Summary;
        protected readonly TreeView Tree;
        protected readonly ScrollView Details;

        private bool _selectingFromCode;

        protected TreeDetailsTab(string label, IInspectorNavigator navigator, float initialTreeWidth) : base(label, navigator)
        {
            var split = new TwoPaneSplitView(0, initialTreeWidth, TwoPaneSplitViewOrientation.Horizontal);
            split.AddToClassList(SplitUssClassName);
            Add(split);

            var treePane = new VisualElement();
            treePane.AddToClassList(TreePaneUssClassName);
            split.Add(treePane);

            treePane.Add(Summary = new MutedLabel(string.Empty));
            Summary.AddToClassList(SummaryUssClassName);

            treePane.Add(Tree = new TreeView { makeItem = () => new TreeRow(), selectionType = SelectionType.Single, fixedItemHeight = TreeItemHeight });
            Tree.AddToClassList(TreeUssClassName);
            Tree.selectedIndicesChanged += OnSelectionChanged;

            split.Add(Details = new ScrollView(ScrollViewMode.Vertical));
            Details.AddToClassList(DetailsUssClassName);
        }

        /// <summary>Called when the user selects the tree item at <paramref name="index"/>, not when the selection is set with <see cref="SelectFromCode"/>.</summary>
        protected abstract void OnItemSelected(int index);

        /// <summary>Selects the tree item <paramref name="id"/> without calling <see cref="OnItemSelected"/>.</summary>
        protected void SelectFromCode(int id)
        {
            _selectingFromCode = true;
            try
            {
                Tree.SetSelectionById(id);
            }
            finally
            {
                _selectingFromCode = false;
            }
        }

        private void OnSelectionChanged(IEnumerable<int> indices)
        {
            if (_selectingFromCode) return;

            var index = indices.DefaultIfEmpty(-1).First();
            if (index >= 0) OnItemSelected(index);
        }
    }
}
