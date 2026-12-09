using System;
using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>Text that navigates when clicked.</summary>
    internal class LinkButton : Button
    {
        public const string UssClassName = "bis-link";

        public LinkButton(string text, Action onClick, string tooltip = null) : base(onClick)
        {
            AddToClassList(UssClassName);
            this.text = text;
            this.tooltip = tooltip;
        }
    }
}
