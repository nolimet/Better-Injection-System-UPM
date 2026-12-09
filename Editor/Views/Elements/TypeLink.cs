using System;
using BetterInjectionSystem.Snapshots;

namespace BetterInjectionSystem.Editor.Views.Elements
{
    /// <summary>The short name of a type that filters the Injections tab on it when clicked, with its full name as tooltip.</summary>
    internal class TypeLink : LinkButton
    {
        public new const string UssClassName = "bis-type-link";

        public TypeLink(Type type, IInspectorNavigator navigator)
            : base(SnapshotTypeNames.Short(type), () => navigator.FindType(type), $"{SnapshotTypeNames.Full(type)}\nClick to find the injections that involve it.") =>
            AddToClassList(UssClassName);
    }
}
