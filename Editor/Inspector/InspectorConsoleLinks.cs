using BetterInjectionSystem.Helpers;
using UnityEditor;

namespace BetterInjectionSystem.Editor.Inspector
{
    /// <summary>
    /// Makes the links in the library's console messages open the <see cref="InjectionInspectorWindow"/>. The library writes them as
    /// <c>&lt;a bisinspector="tab"&gt;</c> (see <see cref="InspectorLinks"/>); the console shows them as links and reports a click through
    /// <see cref="EditorGUI.hyperLinkClicked"/>, with every attribute of the tag in <see cref="HyperLinkClickedEventArgs.hyperLinkData"/>.
    /// A link without that attribute, such as a file link in a stack trace, is left to the console.
    /// </summary>
    [InitializeOnLoad]
    internal static class InspectorConsoleLinks
    {
        static InspectorConsoleLinks() => EditorGUI.hyperLinkClicked += OnHyperLinkClicked;

        private static void OnHyperLinkClicked(EditorWindow window, HyperLinkClickedEventArgs args)
        {
            if (args.hyperLinkData == null || !args.hyperLinkData.TryGetValue(InspectorLinks.LinkAttribute, out var tab)) return;

            InjectionInspectorWindow.OpenTab(tab);
        }
    }
}
