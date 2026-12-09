using System;
using BetterInjectionSystem.Editor.Views;
using BetterInjectionSystem.Editor.Views.Tabs;
using BetterInjectionSystem.Snapshots;
using TestSetup.InspectorStructure;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Inspector
{
    /// <summary>
    /// Window &gt; Better Injection System &gt; Inspector. Shows the injection system from snapshots (<see cref="InjectionSnapshot"/>), so looking never
    /// changes anything: the layers and how they relate, every injected object and where each injected value came from, and the fallback resolver.
    /// With auto refresh on it takes a new snapshot whenever the container changes.
    /// </summary>
    public class InjectionInspectorWindow : EditorWindow, IInspectorNavigator
    {
        public const string RootUssClassName = "bis-root";
        public const string TabsUssClassName = "bis-tabs";
        public const string StatusUssClassName = "bis-status";
        public const string StaleStatusUssClassName = StatusUssClassName + "--stale";

        private const int PollIntervalMs = 500;
        private const string StyleSheetName = "injection-inspector";

        [SerializeField]
        private StyleSheet _style;

        //Only navigation state survives a domain reload, never snapshot data
        [SerializeField] private bool _autoRefresh = true;
        [SerializeField] private string _activeTab;
        [SerializeField] private string _selectedLayerName;
        [SerializeField] private string _searchText;

        private readonly SnapshotSource _source = new();
        private static InspectorTestStructure _testStructure;

        private TabView _tabs;
        private LayersTab _layersTab;
        private InjectionsTab _injectionsTab;
        private FallbackTab _fallbackTab;
        private ToolbarSearchField _search;
        private Label _status;

        [MenuItem("Window/Better Injection System/Inspector")]
        public static void Open() => GetWindow<InjectionInspectorWindow>("Injection Inspector");

        public void CreateGUI()
        {
            //The default reference only reaches windows created after the script was imported, so an already open window looks the style sheet up itself
            if (_style == null) _style = FindStyleSheet();
            if (_style != null) rootVisualElement.styleSheets.Add(_style);
            else Debug.LogWarning($"[Injection Inspector] Could not find the {StyleSheetName}.uss style sheet, the inspector will not lay out correctly. Reimport the package.");
            rootVisualElement.AddToClassList(RootUssClassName);

            rootVisualElement.Add(CreateToolbar());

            _tabs = new TabView();
            _tabs.AddToClassList(TabsUssClassName);
            _tabs.Add(_layersTab = new LayersTab(this));
            _tabs.Add(_injectionsTab = new InjectionsTab(this));
            _tabs.Add(_fallbackTab = new FallbackTab(this));
            _tabs.activeTabChanged += (_, tab) => _activeTab = tab.label;
            rootVisualElement.Add(_tabs);

            _source.AutoRefresh = _autoRefresh;
            _source.Refreshed += OnRefreshed;
            _source.Refresh();

            //Restore what was open before a domain reload
            if (!string.IsNullOrEmpty(_searchText))
            {
                _search.SetValueWithoutNotify(_searchText);
                _injectionsTab.SetSearch(_searchText);
            }

            _layersTab.SelectByName(_selectedLayerName);
            if (_activeTab == InjectionsTab.TabLabel) _tabs.activeTab = _injectionsTab;
            else if (_activeTab == FallbackTab.TabLabel) _tabs.activeTab = _fallbackTab;

            rootVisualElement.schedule.Execute(Poll).Every(PollIntervalMs);
        }

        private static StyleSheet FindStyleSheet()
        {
            foreach (var guid in AssetDatabase.FindAssets($"{StyleSheetName} t:StyleSheet"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) != StyleSheetName) continue;

                var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
                if (sheet != null) return sheet;
            }

            return null;
        }

        private Toolbar CreateToolbar()
        {
            var toolbar = new Toolbar();
            toolbar.Add(new ToolbarButton(_source.Refresh) { text = "Refresh", tooltip = "Take a new snapshot now" });

            var autoRefresh = new ToolbarToggle { text = "Auto refresh", value = _autoRefresh, tooltip = "Take a new snapshot whenever the injection system changes" };
            autoRefresh.RegisterValueChangedCallback(evt =>
            {
                _autoRefresh = _source.AutoRefresh = evt.newValue;
                UpdateStatus();
            });
            toolbar.Add(autoRefresh);

            var testData = new ToolbarMenu { text = "Test data", tooltip = "Create a layer structure with maps and injected objects to try the inspector with" };
            testData.menu.AppendAction("Create fixed structure", _ => CreateTestData(() => InspectorTestStructureBuilder.BuildFixed()));
            testData.menu.AppendAction("Create random structure", _ => CreateTestData(() => InspectorTestStructureBuilder.BuildRandom()));
            testData.menu.AppendAction("Remove test data", _ => RemoveTestData(), _ => _testStructure == null ? DropdownMenuAction.Status.Disabled : DropdownMenuAction.Status.Normal);
            toolbar.Add(testData);

            _status = new Label();
            _status.AddToClassList(StatusUssClassName);
            toolbar.Add(_status);
            toolbar.Add(new ToolbarSpacer { flex = true });

            _search = new ToolbarSearchField { tooltip = "Find injected objects by their type, a field's type or an injected instance's type" };
            _search.RegisterValueChangedCallback(evt =>
            {
                _searchText = evt.newValue;
                _injectionsTab.SetSearch(evt.newValue);
                if (!string.IsNullOrEmpty(evt.newValue)) _tabs.activeTab = _injectionsTab;
            });
            toolbar.Add(_search);
            return toolbar;
        }

        private void Poll()
        {
            _source.Poll();
            UpdateStatus();
            _selectedLayerName = _layersTab != null && _source.Current != null && _source.Current.Snapshot.Layers.TryGetValue(_layersTab.SelectedLayerId, out var layer)
                ? layer.DisplayName
                : _selectedLayerName;
        }

        private void OnRefreshed()
        {
            var query = _source.Current;
            _layersTab.SetSnapshot(query);
            _injectionsTab.SetSnapshot(query);
            _fallbackTab.SetSnapshot(query);
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_status == null || _source.Current == null) return;

            var snapshot = _source.Current.Snapshot;
            var time = snapshot.CapturedAtUtc.ToLocalTime().ToString("HH:mm:ss");
            var stale = _source.IsStale ? "  ·  out of date, press Refresh" : string.Empty;
            _status.text = $"Snapshot {time}  ·  version {snapshot.Version}{stale}";
            _status.EnableInClassList(StaleStatusUssClassName, _source.IsStale);
        }

        private void CreateTestData(Func<InspectorTestStructure> build)
        {
            try
            {
                RemoveTestData();
                _testStructure = build();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            _source.Refresh();
        }

        private void RemoveTestData()
        {
            _testStructure?.Dispose();
            _testStructure = null;
            _source.Refresh();
        }

        void IInspectorNavigator.ShowLayer(Guid layerId)
        {
            _tabs.activeTab = _layersTab;
            _layersTab.Select(layerId);
        }

        void IInspectorNavigator.ShowTarget(int targetId)
        {
            _tabs.activeTab = _injectionsTab;
            _injectionsTab.SelectTarget(targetId);
        }

        void IInspectorNavigator.FindType(Type type)
        {
            //Sets the field, its change callback filters the Injections tab and switches to it
            _search.value = type == null ? string.Empty : SnapshotTypeNames.Full(type);
            _tabs.activeTab = _injectionsTab;
        }
    }
}
