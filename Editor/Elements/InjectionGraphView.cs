using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Elements
{
    public class InjectionGraphView : VisualElement
    {
        private readonly InjectionSnapshot _snapshot = InjectionSnapshot.Create();
        private readonly NodeCanvas _canvas;

        public InjectionGraphView()
        {
            ScrollView scrollView = new();
            Add(scrollView);
            _canvas = new NodeCanvas();
            scrollView.Add(_canvas);
        }

        public void Refresh()
        {
            _snapshot.Refresh();
        }

        public void ShowLayers()
        {
            _canvas.ShowLayers(_snapshot);
        }
    }
}
