using System;
using System.Collections.Generic;
using System.Reflection;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Enums;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Interfaces
{
    internal interface IInternalInjectionHandle
    {
        Guid Id { get; }
        void InternalDispose();
    }

    internal interface IInternalInjectionInstanceHandle : IInternalInjectionHandle
    {
        BindingPointer BindingPointer { get; }
        BindType BindingType { get; }
        object Instance { get; }

        /// <summary>The type the handle was resolved for.</summary>
        Type RequestedType { get; }
    }

    internal interface IInternalInjectedObjectHandle : IInjectedObjectHandle, IInternalInjectionHandle
    {
        IInjectionLayerHandle LayerHandle { get; }
        object Target { get; }
        IReadOnlyList<IInjectedFieldHandle> FieldHandles { get; }
    }

    internal interface IInjectedFieldHandle : IInjectionHandle
    {
        BindingPointer BindingPointer { get; }

        FieldInfo FieldInfo { get; }
        object Target { get; }
        BindType BindingType { get; }

        /// <summary>The current value of the field, which user code may have reassigned since the injection.</summary>
        object Instance { get; }

        /// <summary>The instance the field was set to by the injection, <c>null</c> once the handle is released. Only for diagnostics, compared with <see cref="Instance"/>.</summary>
        object InjectedInstance { get; }

        /// <summary>The legacy attribute of the fallback resolver the field was injected because of, <c>null</c> when it is marked <c>[Inject]</c>. Only for diagnostics.</summary>
        Type LegacyAttribute { get; }
    }

    internal interface IInternalInjectionLayerHandle : IInjectionMapHandle, IInternalInjectionHandle
    {
        InjectionLayer Layer { get; }
    }

    [PublicAPI]
    public interface IInjectionHandle : IDisposable
    {
        /// <summary>
        /// Indicates whether the injection handle has been extinguished, meaning it is no longer usable
        /// and its associated resources have been released or disposed.
        /// </summary>
        /// <remarks>
        /// When the <c>IsExtinguished</c> property returns <c>true</c>, further operations
        /// on the handle may throw an exception or be ignored. This property is useful for checking
        /// the validity of a handle before attempting operations that require it to be active.
        /// </remarks>
        /// <value>
        /// Returns <c>true</c> if the handle has been extinguished; otherwise, <c>false</c>.
        /// </value>
        public bool IsExtinguished { get; }

        /// <summary>
        /// Releases the resources managed by this handle. Once called, the handle is considered extinguished, and any attempt
        /// to use it will result in undefined behavior. Depending on the implementation, the release process may also invoke
        /// cleanup routines or notify dependent systems.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// Thrown if the handle has already been disposed or released.
        /// </exception>
        /// <remarks>
        /// The specific behavior of this method can vary based on the implementation and context in which the handle is being used.
        /// Typical scenarios include releasing injected fields, clearing dependency bindings, or notifying parent systems about
        /// the release of an injected object.
        /// </remarks>
        public new void Dispose();
    }

    [PublicAPI]
    // ReSharper disable once PossibleInterfaceMemberAmbiguity
    public interface IInjectedObjectHandle : IInjectionHandle { }

    [PublicAPI]
    public interface IInjectionInstanceHandle : IInjectionHandle { }

    [PublicAPI]
    // ReSharper disable once PossibleInterfaceMemberAmbiguity
    public interface IInjectionInstanceHandle<out T> : IInjectionInstanceHandle where T : class
    {
        /// <summary>
        /// Retrieves the instance of the object managed by this handle. If the instance has not
        /// been resolved yet, it will be created using the provided factory method.
        /// Subsequent calls will return the same resolved instance.
        /// </summary>
        /// <returns>
        /// The instance of the object managed by this handle, or null if the factory method is not available
        /// or the handle has been extinguished.
        /// </returns>
        /// <exception cref="BetterInjectionSystem.Exceptions.ExtinguishedHandleException">
        /// Thrown if the handle has been extinguished or released prior to this call.
        /// </exception>
        public T GetInstance();
    }

    [PublicAPI]
    // ReSharper disable once PossibleInterfaceMemberAmbiguity
    public interface IInjectionMapHandle : IInjectionHandle { }

    [PublicAPI]
    // ReSharper disable once PossibleInterfaceMemberAmbiguity
    public interface IInjectionLayerHandle : IInjectionHandle { }

    /// <summary>
    /// The handle of a registered <see cref="IFallbackResolver"/>. Disposing it unregisters the resolver: everything resolved through it is released
    /// (<see cref="IFallbackResolver.Release"/> is called for each instance), the <c>[Inject]</c> fields holding those instances are set to <c>null</c>
    /// and their instance handles are extinguished.
    /// </summary>
    [PublicAPI]
    // ReSharper disable once PossibleInterfaceMemberAmbiguity
    public interface IFallbackResolverHandle : IInjectionHandle { }
}
