using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>One item of a tab's tree: a name and a muted detail after it, like a count or the layer it is on.</summary>
    internal class TreeRow : VisualElement
    {
        public const string UssClassName = "bis-tree-row";
        public const string NameUssClassName = UssClassName + "__name";
        public const string DetailUssClassName = UssClassName + "__detail";

        private readonly Label _name = new();
        private readonly Label _detail = new();

        public TreeRow()
        {
            AddToClassList(UssClassName);
            _name.AddToClassList(NameUssClassName);
            _detail.AddToClassList(DetailUssClassName);
            Add(_name);
            Add(_detail);
        }

        public void Set(string name, string detail)
        {
            _name.text = name;
            _detail.text = detail;
        }
    }
}
