using BetterInjectionSystem.Editor.Elements;
using TestSetup.InspectorStructure;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Inspector
{
    /// <summary>
    /// Shows what the injection system is doing. For now only the canvas: a zoomable graph with the root layer.
    /// </summary>
    public class InjectionInspectorWindow : EditorWindow
    {
        [SerializeField]
        private StyleSheet _nodeStyle;

        private InjectionGraphView _graph;
        private TwoPaneSplitView _splitView;
        private InspectorTestStructure _testFixture;

        [MenuItem("Window/Better Injection System/Inspector")]
        public static void Open() => GetWindow<InjectionInspectorWindow>("Injection Inspector");

        public void CreateGUI()
        {
            rootVisualElement.styleSheets.Add(_nodeStyle);

            var toolBar = new Toolbar();
            _graph = new InjectionGraphView();

            rootVisualElement.Add(toolBar);
            toolBar.Add(new ToolbarButton(RefreshGraph) { text = "Refresh" });
            toolBar.Add(new ToolbarButton(CreateTestData) { text = "Create Test Data" });

            _splitView = new TwoPaneSplitView();
            rootVisualElement.Add(_splitView);
            var fixedPanel = new VisualElement();
            fixedPanel.style.flexGrow = 0;
            _splitView.Add(fixedPanel);
            _splitView.Add(_graph);

            _splitView.fixedPaneIndex = 0;
        }

        private void CreateTestData()
        {
            _testFixture?.Dispose();
            _testFixture = InspectorTestStructureBuilder.BuildFixed();
        }

        private void RefreshGraph()
        {
            _graph.Refresh();
            _graph.ShowLayers();
        }
    }
}
