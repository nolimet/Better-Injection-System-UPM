using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>A small rounded tag, its <see cref="ChipKind"/> picks its color.</summary>
    internal class Chip : Label
    {
        public const string UssClassName = "bis-chip";
        public const string InfoUssClassName = UssClassName + "--info";
        public const string LifetimeUssClassName = UssClassName + "--lifetime";
        public const string FallbackUssClassName = UssClassName + "--fallback";
        public const string WarningUssClassName = UssClassName + "--warning";
        public const string OkUssClassName = UssClassName + "--ok";

        public Chip(string text, ChipKind kind = ChipKind.Info, string tooltip = null) : base(text)
        {
            AddToClassList(UssClassName);
            AddToClassList(KindUssClassName(kind));
            this.tooltip = tooltip;
        }

        private static string KindUssClassName(ChipKind kind) => kind switch
        {
            ChipKind.Lifetime => LifetimeUssClassName,
            ChipKind.Fallback => FallbackUssClassName,
            ChipKind.Warning => WarningUssClassName,
            ChipKind.Ok => OkUssClassName,
            _ => InfoUssClassName
        };
    }
}
