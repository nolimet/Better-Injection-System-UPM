using System;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;
using JetBrains.Annotations;

namespace BetterInjectionSystem
{
    /// <summary>
    /// Provides the main entry point and facade for registering dependency mappings, resolving dependencies, and performing field injection.
    /// </summary>
    [PublicAPI]
    public static class Injector
    {
        internal static readonly DiContainer Container = new();

        /// <summary>
        /// Registers a new mapping in the dependency injection container.
        /// This method allows adding a custom dependency map to the container, enabling custom binding and resolution logic for dependencies.
        /// </summary>
        /// <param name="map">The injection map to register. Cannot be null.</param>
        /// <param name="layerHandle">The layer into which the map will be registered. Cannot be null.</param>
        /// <returns>A handle to the registered injection map, which manages its lifecycle and allows for proper cleanup.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="map"/> or <paramref name="layerHandle"/> is <c>null</c>.</exception>
        /// <exception cref="ExtinguishedHandleException">Thrown when <paramref name="layerHandle"/> has been extinguished.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the map defines no bindings.</exception>
        /// <exception cref="InvalidBindingException">Thrown when a binding in the map is invalid.</exception>
        /// <exception cref="AggregateException">Thrown when multiple exceptions occur during map construction or validation.</exception>
        /// <exception cref="MapAlreadyRegisteredException">
        /// Thrown when this <paramref name="map"/> instance is already registered (on any layer) and its handle wasn't disposed, or when it
        /// registers itself from its own <c>Construct</c>. Nothing is constructed. Registering another instance of the same map type on the
        /// same layer is allowed, but logs a warning.
        /// </exception>
        /// <remarks>
        /// When the map binds a type that a map on the same layer (or the map itself) already binds, the binding registered last wins and a
        /// warning lists the types. Types the two bindings only share as an alias from the .NET SDK or Unity (<c>MonoBehaviour</c>,
        /// <c>Component</c>...) are left out of that warning.
        /// </remarks>
        [MustUseReturnValue]
        public static IInjectionMapHandle RegisterMap([NotNull] IInjectionMap map, [NotNull] IInjectionLayerHandle layerHandle) => Container.RegisterMap(map, layerHandle);

        /// <summary>
        /// Registers a new mapping in the dependency injection container.
        /// This overload allows the registration of a new mapping using a type that implements the <see cref="IInjectionMap"/> interface.
        /// The mapping is automatically instantiated and associated with the specified injection layer.
        /// </summary>
        /// <typeparam name="T">The type of the injection map to register. It must implement the <see cref="IInjectionMap"/> interface and have a parameterless constructor.</typeparam>
        /// <param name="layerHandle">The layer into which the map will be registered. Cannot be null.</param>
        /// <returns>A handle to the registered injection map, which manages its lifecycle and allows for proper cleanup.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="layerHandle"/> is <c>null</c>.</exception>
        /// <exception cref="ExtinguishedHandleException">Thrown when <paramref name="layerHandle"/> has been extinguished.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the map defines no bindings.</exception>
        /// <exception cref="InvalidBindingException">Thrown when a binding in the map is invalid.</exception>
        /// <exception cref="AggregateException">Thrown when multiple exceptions occur during map construction or validation.</exception>
        [MustUseReturnValue]
        public static IInjectionMapHandle RegisterMap<T>([NotNull] IInjectionLayerHandle layerHandle) where T : IInjectionMap, new()
            => RegisterMap(new T(), layerHandle);

        /// <summary>
        /// Resolves a dependency of the specified type from the dependency injection container and returns a handle for managing its lifecycle.
        /// This method is particularly useful when explicit control over the resolved instance's lifetime is required.
        /// </summary>
        /// <typeparam name="T">The type of the dependency to resolve. Must be a class type.</typeparam>
        /// <param name="layer">The layer or context from which the dependency should be resolved. Cannot be null.</param>
        /// <returns>An instance handle of type <see cref="IInjectionInstanceHandle{T}"/> that provides access to the resolved dependency and manages its lifecycle.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="layer"/> is <c>null</c>.</exception>
        /// <exception cref="ExtinguishedHandleException">Thrown when <paramref name="layer"/> has been extinguished.</exception>
        /// <exception cref="ResolveFailedException">Thrown when a binding for type <typeparamref name="T"/> cannot be resolved in the specified layer hierarchy.</exception>
        [MustDisposeResource]
        public static IInjectionInstanceHandle<T> ResolveHandle<T>([NotNull] IInjectionLayerHandle layer) where T : class => Container.InstanceResolver.Resolve<T>(layer);

        /// <summary>
        /// Injects dependencies into the specified target object using the dependency injection container.
        /// Resolves and assigns the required dependencies to the fields decorated with <see cref="Attributes.InjectAttribute"/> of the target object.
        /// This method supports dependency injection into existing object instances to enable their functionality.
        /// <para>
        /// Injecting a target that has already been injected on <paramref name="layer"/> returns its existing handle.
        /// A target whose <see cref="DeferInjection{T}"/> is still pending is not injected yet, so it throws like any target with missing bindings, and the deferred injection stays pending.
        /// </para>
        /// </summary>
        /// <typeparam name="T">The type of the target object into which dependencies will be injected. Must be a class type.</typeparam>
        /// <param name="target">The object instance into which dependencies will be injected. Cannot be null.</param>
        /// <param name="layer">The injection layer handle indicating the scope or context for resolving dependencies. Cannot be null.</param>
        /// <returns>An <see cref="IInjectedObjectHandle"/> that manages the lifecycle of the injected dependencies.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/> or <paramref name="layer"/> is <c>null</c>.</exception>
        /// <exception cref="ExtinguishedHandleException">Thrown when <paramref name="layer"/> has been extinguished.</exception>
        /// <exception cref="InvalidInjectionTargetException">Thrown when <paramref name="target"/> is not a class or contains no fields decorated with <see cref="Attributes.InjectAttribute"/>.</exception>
        /// <exception cref="AlreadyInjectedException">Thrown when <paramref name="target"/> has already been injected, or is pending a deferred injection, in a different layer.</exception>
        /// <exception cref="CyclicDependencyException">Thrown when a cyclic dependency is detected in the dependency graph of <typeparamref name="T"/>.</exception>
        /// <exception cref="InjectionFailedException">Thrown when one or more required dependencies cannot be resolved. Each failed field is listed as a <see cref="ResolveFailedException"/> in its inner exceptions.</exception>
        [MustUseReturnValue]
        public static IInjectedObjectHandle Inject<T>([NotNull] T target, [NotNull] IInjectionLayerHandle layer) where T : class => Container.ObjectResolver.Resolve(target, layer);

        /// <summary>
        /// Injects the target like <see cref="Inject{T}"/> when every <see cref="Attributes.InjectAttribute"/> field can be resolved,
        /// otherwise keeps the injection pending on <paramref name="layer"/> until a registration makes that possible.
        /// </summary>
        /// <remarks>
        /// <list type="bullet">
        /// <item><description>
        /// <b>Resolvable now:</b> the target is injected and <paramref name="callback"/> is invoked before this method returns.
        /// </description></item>
        /// <item><description>
        /// <b>Pending:</b> nothing is set on the target. Every map registered on <paramref name="layer"/> or one of its parents checks it again.
        /// The registration that makes every field resolvable injects the target and, once it has finished, invokes <paramref name="callback"/>
        /// outside the container lock on the registering thread, so the callback may register maps, inject or dispose handles itself.
        /// </description></item>
        /// <item><description>
        /// <b>Failed:</b> when a binding fails to create its instance while a pending injection is completed, the target is left untouched,
        /// the returned handle is extinguished and the exception goes to <paramref name="onFailed"/> (it is logged without one, or when it throws).
        /// It never escapes the map registration. An exception thrown by <paramref name="callback"/> itself is logged and not passed to
        /// <paramref name="onFailed"/>, the injection did succeed; that also holds when the target is injected right away.
        /// </description></item>
        /// <item><description>
        /// <b>Cancelled:</b> disposing the returned handle or <paramref name="layer"/> while pending cancels the injection without invoking
        /// <paramref name="callback"/>. Once injected, the handle releases the fields like one from <see cref="Inject{T}"/>.
        /// </description></item>
        /// <item><description>
        /// <b>Already pending:</b> deferring the target again on <paramref name="layer"/> returns the existing handle and ignores the new
        /// <paramref name="callback"/>. <see cref="Inject{T}"/> on it throws an <see cref="InjectionFailedException"/> and it stays pending.
        /// </description></item>
        /// </list>
        /// </remarks>
        /// <typeparam name="T">The type of the target object into which dependencies will be injected. Must be a class type.</typeparam>
        /// <param name="target">The object instance into which dependencies will be injected. Cannot be null.</param>
        /// <param name="layer">The layer the dependencies are resolved from, and on which the injection waits when it cannot be completed yet. Cannot be null.</param>
        /// <param name="callback">Invoked once the target has been injected. Cannot be null.</param>
        /// <param name="onFailed">Optional. Invoked instead of <paramref name="callback"/> when a pending injection fails while it is being completed. The failure is logged when omitted.</param>
        /// <returns>An <see cref="IInjectedObjectHandle"/> for the injection, whether it was completed right away or is still pending.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/>, <paramref name="layer"/> or <paramref name="callback"/> is <c>null</c>.</exception>
        /// <exception cref="ExtinguishedHandleException">Thrown when <paramref name="layer"/> has been extinguished.</exception>
        /// <exception cref="InvalidInjectionTargetException">Thrown when <paramref name="target"/> is not a class or contains no fields decorated with <see cref="Attributes.InjectAttribute"/>.</exception>
        /// <exception cref="AlreadyInjectedException">Thrown when <paramref name="target"/> has already been injected, or is pending a deferred injection, in a different layer.</exception>
        /// <exception cref="CyclicDependencyException">Thrown when a cyclic dependency is detected in the dependency graph of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue]
        public static IInjectedObjectHandle DeferInjection<T>([NotNull] T target, [NotNull] IInjectionLayerHandle layer, [NotNull] Action callback, [CanBeNull] Action<Exception> onFailed = null) where T : class
            => Container.ObjectResolver.DeferInjection(target, layer, callback, onFailed);

        /// <summary>
        /// Registers the resolver the injector falls back on for types that no layer can resolve, for instance to bridge to an older injection system while migrating away from it.
        /// Only one fallback resolver can be registered at a time.
        /// <para>
        /// <see cref="ResolveHandle{T}"/>, <see cref="Inject{T}"/> and <see cref="DeferInjection{T}"/> first look for a binding in the layer and its parents.
        /// Only when there is none, <see cref="IFallbackResolver.CanResolve"/> is asked, and when it returns <c>true</c> the instance comes from <see cref="IFallbackResolver.Resolve"/>.
        /// A type that has been resolved through the fallback resolver once keeps resolving through it, also once a layer binds it, until the fallback resolver is unregistered
        /// or no longer resolves it. One warning is logged per registration, the first time a type is resolved through it or a field is injected because of one of its legacy
        /// attributes, pointing to the inspector window for the rest; and one per type the first time a layer binding of such a type is skipped.
        /// </para>
        /// <para>
        /// The fallback resolver owns the instances: the injector does not cache or dispose them, it calls <see cref="IFallbackResolver.Release"/> once for every
        /// instance it resolved, when the field or instance handle holding it is released. When the fallback resolver raises <see cref="IFallbackResolver.ForceReleased"/>,
        /// every <c>[Inject]</c> field holding that instance is set to <c>null</c> and its instance handles are extinguished, like releasing a map does.
        /// </para>
        /// <para>
        /// While it is registered, fields marked with one of its <see cref="IFallbackResolver.LegacyInjectAttributes"/> are injected like <c>[Inject]</c> fields
        /// (bindings first, then the fallback resolver). Such a field counts as using the fallback resolver for its one warning. Once it is unregistered they are
        /// no longer injected, fields already injected from a binding keep their value.
        /// </para>
        /// <para>
        /// Registering it completes the pending <see cref="DeferInjection{T}"/> injections that only waited for types it can resolve, their callbacks are invoked before this method returns.
        /// Disposing the returned handle, or <see cref="InjectionLayerManager.ClearRootLayer"/>, unregisters it and releases everything resolved through it.
        /// </para>
        /// </summary>
        /// <param name="resolver">The fallback resolver. Cannot be null.</param>
        /// <returns>A handle that unregisters the fallback resolver when disposed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="resolver"/> is <c>null</c>.</exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <see cref="IFallbackResolver.LegacyInjectAttributes"/> of <paramref name="resolver"/> is <c>null</c>, or contains <c>null</c> or a type that is not an attribute.
        /// </exception>
        /// <exception cref="InvalidOperationException">Thrown when a fallback resolver is already registered.</exception>
        [MustUseReturnValue]
        public static IFallbackResolverHandle RegisterFallbackResolver([NotNull] IFallbackResolver resolver) => Container.RegisterFallbackResolver(resolver);

        public static bool LayerContainsType<T>([NotNull] IInjectionLayerHandle layer) => Container.LayerContainsType(typeof(T), layer);
    }
}
