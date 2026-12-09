using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>Elements laid out next to each other, wrapping when the window is narrow.</summary>
    internal class Line : VisualElement
    {
        public const string UssClassName = "bis-line";

        public Line(params VisualElement[] content)
        {
            AddToClassList(UssClassName);
            foreach (var element in content) Add(element);
        }
    }
}
