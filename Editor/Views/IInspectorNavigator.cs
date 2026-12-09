using System;

namespace BetterInjectionSystem.Editor.Views
{
    /// <summary>Lets one tab of the inspector jump to an item in another tab.</summary>
    internal interface IInspectorNavigator
    {
        /// <summary>Opens the Layers tab with <paramref name="layerId"/> selected.</summary>
        void ShowLayer(Guid layerId);

        /// <summary>Opens the Injections tab with the injected target <paramref name="targetId"/> selected.</summary>
        void ShowTarget(int targetId);

        /// <summary>Opens the Injections tab filtered on <paramref name="type"/>.</summary>
        void FindType(Type type);
    }
}
