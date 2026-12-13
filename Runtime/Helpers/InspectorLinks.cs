namespace BetterInjectionSystem.Helpers
{
    /// <summary>
    /// Points log messages at the Inspector window of the Unity editor (<c>BetterInjectionSystem.Editor</c>, which reads these constants through <c>InternalsVisibleTo</c>).
    /// <para>
    /// In the Unity editor the window's menu path becomes a console link: a rich text <c>&lt;a&gt;</c> tag with the <see cref="LinkAttribute"/> attribute, whose value
    /// names the tab to open. The editor assembly handles a click on it (<c>EditorGUI.hyperLinkClicked</c>) by opening the window on that tab.
    /// Elsewhere (.NET, a Unity player) the message only names the menu path.
    /// </para>
    /// </summary>
    internal static class InspectorLinks
    {
        /// <summary>The menu item that opens the Inspector window.</summary>
        internal const string MenuPath = "Window/Better Injection System/Inspector";

        /// <summary>The attribute of the console link, its value is the tab to open. Lower case only, so no rich text parser changes it.</summary>
        internal const string LinkAttribute = "bisinspector";

        /// <summary>The value of <see cref="LinkAttribute"/> that opens the Fallback resolver tab.</summary>
        internal const string FallbackTab = "fallback";

        /// <summary><see cref="MenuPath"/>, as a console link that opens <paramref name="tab"/> in the Unity editor.</summary>
        internal static string To(string tab)
        {
#if UNITY_EDITOR
            return $"<a {LinkAttribute}=\"{tab}\">{MenuPath}</a>";
#else
            return MenuPath;
#endif
        }
    }
}
