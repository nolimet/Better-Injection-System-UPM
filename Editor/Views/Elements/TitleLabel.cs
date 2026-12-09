using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>The heading of a details pane or of a <see cref="Card"/>.</summary>
    internal class TitleLabel : Label
    {
        public const string UssClassName = "bis-title";

        public TitleLabel(string text) : base(text) => AddToClassList(UssClassName);
    }
}
