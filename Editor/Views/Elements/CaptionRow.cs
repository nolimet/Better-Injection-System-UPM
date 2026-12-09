using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>A <see cref="Line"/> that starts with a fixed width caption, like "Binding" or "Registered on", followed by its content.</summary>
    internal class CaptionRow : Line
    {
        public const string RowUssClassName = "bis-row";
        public const string CaptionUssClassName = RowUssClassName + "__caption";

        public CaptionRow(string caption, params VisualElement[] content)
        {
            AddToClassList(RowUssClassName);

            var label = new Label(caption);
            label.AddToClassList(CaptionUssClassName);
            Add(label);

            foreach (var element in content) Add(element);
        }

        public CaptionRow(string caption, string text) : this(caption, new TextLabel(text))
        {
        }
    }
}
