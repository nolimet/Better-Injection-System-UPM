using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>A bordered block that groups the lines about one thing, like one injected field.</summary>
    internal class Card : VisualElement
    {
        public const string UssClassName = "bis-card";

        public Card() => AddToClassList(UssClassName);
    }
}
