using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Elements.Nodes
{
    internal abstract class BaseNode : VisualElement
    {
        private const string ussClassName = "node";

        protected BaseNode()
        {
            AddToClassList(ussClassName);
        }
    }
}
