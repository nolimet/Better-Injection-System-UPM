using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>A collapsible section of a details pane, open by default.</summary>
    internal class Section : Foldout
    {
        public const string UssClassName = "bis-section";

        public Section(string title, bool open = true)
        {
            AddToClassList(UssClassName);
            text = title;
            value = open;
        }
    }
}
