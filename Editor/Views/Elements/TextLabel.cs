using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>Plain body text that wraps.</summary>
    internal class TextLabel : Label
    {
        public const string UssClassName = "bis-text";

        public TextLabel(string text) : base(text) => AddToClassList(UssClassName);
    }
}
