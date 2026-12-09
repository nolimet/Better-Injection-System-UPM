using System;
using UnityEditor;
using UnityEngine;
using BetterInjectionSystem.Editor.Views.Elements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace BetterInjectionSystem.Editor.Views
{
    /// <summary>
    /// Ping and Select for injected objects and instances that are Unity objects. The snapshot only holds them weakly; the object is fetched when the
    /// button is clicked and not kept, and a destroyed or collected object is reported instead of selected.
    /// </summary>
    internal static class UnityObjectActions
    {
        /// <summary>Ping and Select buttons when <paramref name="reference"/> is a Unity object that still exists, a note when it is gone, <c>null</c> for plain C# objects.</summary>
        public static VisualElement Create(WeakReference reference)
        {
            var target = reference.Target;
            if (target == null) return new MutedLabel("(the object has been garbage collected)");
            if (target is not Object) return null;

            //Unity's == is false for a destroyed object, even while the C# object is still around
            if ((Object)target == null) return new MutedLabel("(the Unity object has been destroyed)");

            return new Line(
                new Button(() => Ping(reference)) { text = "Ping", tooltip = "Highlight it in the Hierarchy or Project window" },
                new Button(() => Select(reference)) { text = "Select", tooltip = "Select it, or the GameObject of a component" });
        }

        private static void Ping(WeakReference reference)
        {
            if (Resolve(reference) is { } unityObject) EditorGUIUtility.PingObject(unityObject);
        }

        private static void Select(WeakReference reference)
        {
            var unityObject = Resolve(reference);
            if (unityObject == null) return;

            if (unityObject is Component component) Selection.activeGameObject = component.gameObject;
            else Selection.activeObject = unityObject;
        }

        private static Object Resolve(WeakReference reference)
        {
            var unityObject = reference.Target as Object;
            if (unityObject != null) return unityObject;

            Debug.LogWarning("[Injection Inspector] The object no longer exists, refresh the inspector.");
            return null;
        }
    }
}
