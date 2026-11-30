using System;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;
using JetBrains.Annotations;

namespace BetterInjectionSystem
{
    /// <summary>
    /// Provides management of dependency injection layers within the injection container hierarchy.
    /// </summary>
    [PublicAPI]
    public static class InjectionLayerManager
    {
        /// <summary>
        /// Retrieves the root layer currently configured in the injection container hierarchy.
        /// The root layer serves as the primary starting point for dependency injection layers,
        /// determining the overall order and hierarchy of injected objects.
        /// </summary>
        /// <returns>An object implementing <see cref="IInjectionLayerHandle"/> representing the root layer.</returns>
        [NotNull]
        [MustUseReturnValue]
        public static IInjectionLayerHandle GetRootLayer() => Injector.Container.GetRootLayer();

        /// <summary>
        /// Adds a new injection layer to the container, establishing it as a child of the specified parent layer.
        /// The new layer inherits hierarchy and dependency resolution rules based on the provided parent layer.
        /// </summary>
        /// <param name="parent">The parent layer to which the new layer will be attached. Cannot be null.</param>
        /// <param name="layerId">An optional unique identifier or name for the new layer.</param>
        /// <returns>A handle representing the newly created injection layer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="parent"/> is <c>null</c>.</exception>
        /// <exception cref="ExtinguishedHandleException">Thrown when <paramref name="parent"/> has been extinguished.</exception>
        /// <exception cref="ArgumentException">Thrown when a layer with the specified <paramref name="layerId"/> already exists.</exception>
        [NotNull]
        [MustUseReturnValue]
        public static IInjectionLayerHandle AddLayer([NotNull] IInjectionLayerHandle parent, [CanBeNull] string layerId = null) => Injector.Container.AddLayer(parent, layerId);

        /// <summary>
        /// Attempts to retrieve a dependency injection layer by its unique identifier.
        /// If the layer exists, it is returned in the output parameter.
        /// </summary>
        /// <param name="layerId">The unique identifier of the layer to retrieve. Cannot be null.</param>
        /// <param name="layer">When this method returns, contains an object implementing <see cref="IInjectionLayerHandle"/> representing the requested layer if found,
        /// or <c>null</c> if the layer could not be located.</param>
        /// <returns><c>true</c> if the layer with the specified identifier was found; otherwise, <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="layerId"/> is <c>null</c>.</exception>
        public static bool TryGetLayer([NotNull] string layerId, out IInjectionLayerHandle layer) => Injector.Container.TryGetLayer(layerId, out layer);

        /// <summary>
        /// Retrieves a specific dependency injection layer by its unique name within the injection container hierarchy.
        /// The method allows precise access to a named layer for targeted operations.
        /// </summary>
        /// <param name="layerName">The unique name of the injection layer to retrieve. Cannot be null.</param>
        /// <returns>An object implementing <see cref="IInjectionLayerHandle"/> representing the specified layer if found; otherwise, <c>null</c>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="layerName"/> is <c>null</c>.</exception>
        [CanBeNull]
        [MustUseReturnValue]
        public static IInjectionLayerHandle GetLayer([NotNull] string layerName) => Injector.Container.GetLayer(layerName);

        /// <summary>
        /// Removes the root layer and all associated layers from the injection
        /// container. This operation disposes of any resources tied to the root
        /// layer, resets the root layer reference, and clears the layer hierarchy.
        /// </summary>
        public static void ClearRootLayer() => Injector.Container.ClearRootLayer();
    }
}
