using System;
using System.Collections.Generic;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Interfaces
{
    /// <summary>
    /// A resolver the injector asks for types that no layer can resolve, registered with <see cref="Injector.RegisterFallbackResolver"/>.
    /// Meant to bridge to another (older) injection system while migrating away from it.
    /// <para>
    /// The fallback owns the instances it hands out: it decides about caching and lifetime, the injector never creates, caches or disposes them.
    /// Every successful <see cref="Resolve"/> is matched by exactly one <see cref="Release"/> once the injector lets go of the instance,
    /// unless the fallback released the instance itself first by raising <see cref="ForceReleased"/>. A reference count therefore stays correct.
    /// </para>
    /// <para>
    /// Every member is called under the container lock. Raising <see cref="ForceReleased"/> may happen from any thread, also from within <see cref="Release"/>,
    /// but no other injector method may be called from within these members.
    /// </para>
    /// </summary>
    [PublicAPI]
    public interface IFallbackResolver
    {
        /// <summary>
        /// Whether <paramref name="type"/> can be resolved. Must not create anything, it is also used to check whether an injection can be completed,
        /// so it can be called without a <see cref="Resolve"/> following it. Not cached, it is asked again on every resolve.
        /// </summary>
        /// <param name="type">The requested type, the type of the <c>[Inject]</c> field or the type argument of <see cref="Injector.ResolveHandle{T}"/>.</param>
        bool CanResolve([NotNull] Type type);

        /// <summary>
        /// Returns the instance for <paramref name="type"/>, only called after <see cref="CanResolve"/> returned <c>true</c>.
        /// The result must not be <c>null</c> and must be assignable to <paramref name="type"/>.
        /// </summary>
        /// <param name="type">The requested type.</param>
        [NotNull]
        object Resolve([NotNull] Type type);

        /// <summary>
        /// The injector no longer uses <paramref name="instance"/>, which was returned by <see cref="Resolve"/> for <paramref name="type"/>.
        /// Called once for every successful <see cref="Resolve"/>, but not for instances the fallback released itself through <see cref="ForceReleased"/>.
        /// </summary>
        /// <param name="type">The type <paramref name="instance"/> was resolved for.</param>
        /// <param name="instance">The released instance.</param>
        void Release([NotNull] Type type, [NotNull] object instance);

        /// <summary>
        /// Raised by the fallback when it released an instance on its own, while the injector may still be using it.
        /// The injector then lets go of every reference to it, like releasing a map does for its bindings: every <c>[Inject]</c> field holding it is set
        /// to <c>null</c> and its instance handles are extinguished. <see cref="Release"/> is not called for those.
        /// </summary>
        event Action<object> ForceReleased;

        /// <summary>
        /// Attributes of the old injection system that mark a field to inject, like <c>[Inject]</c> does. While this fallback resolver is registered, a field
        /// marked with one of them is injected by <see cref="Injector.Inject{T}"/> and <see cref="Injector.DeferInjection{T}"/> as if it were marked <c>[Inject]</c>:
        /// bindings first, then this fallback resolver. That way classes still written for the old system work without changing their attributes first.
        /// <para>
        /// Return an empty list when there are none. Read once by <see cref="Injector.RegisterFallbackResolver"/>, later changes to the list are not seen.
        /// Only fields count, the attribute's own properties (an id, optional) are ignored. A field injected because of one of them counts as using this fallback resolver, see the warning described at <see cref="Injector.RegisterFallbackResolver"/>.
        /// </para>
        /// </summary>
        [NotNull, ItemNotNull]
        IReadOnlyList<Type> LegacyInjectAttributes { get; }
    }
}
