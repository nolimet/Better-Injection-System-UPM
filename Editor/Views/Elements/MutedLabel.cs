using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>Secondary text: full type names, "on", "from", counts and empty states.</summary>
    internal class MutedLabel : Label
    {
        public const string UssClassName = "bis-muted";

        public MutedLabel(string text) : base(text) => AddToClassList(UssClassName);
    }
}
