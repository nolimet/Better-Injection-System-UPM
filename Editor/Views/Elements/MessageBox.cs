using UnityEngine.UIElements;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>A help box explaining an empty state, or warning about something that needs attention.</summary>
    internal class MessageBox : HelpBox
    {
        public const string UssClassName = "bis-message";

        public MessageBox(string text, HelpBoxMessageType type = HelpBoxMessageType.Info) : base(text, type) => AddToClassList(UssClassName);
    }
}
