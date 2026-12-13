using System;
using BetterInjectionSystem.Data;
using BetterInjectionSystem.Enums;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Interfaces
{
    //TODO Fix naming of interfaces a bit and add documentation
    internal interface IBindData
    {
        Guid Id { get; }
        BindType BindType { get; }
        Type InstanceType { get; }
        AliasData Alias { get; }

        object GetInstance(Guid layerId);

        /// <summary>What the binding currently holds, without creating anything. Only for diagnostics.</summary>
        BindingInstanceState GetInstanceState();
    }

    internal interface IFactoryBinding : IBindData
    {
        void RemoveInstanceForLayer(Guid layerId);
        void ReturnPooledInstance(object instance);
    }

    /// <summary>
    /// Provides a fluent configuration interface for binding a dependency of type <typeparamref name="T"/> to alias types or interfaces.
    /// </summary>
    /// <typeparam name="T">The concrete or implementation type being bound.</typeparam>
    /// <typeparam name="TBinding">The return type for fluent chaining.</typeparam>
    /// <typeparam name="TAllBinding">The return type of <see cref="AsAll"/>, which additionally exposes <c>Except</c>.</typeparam>
    public interface IBinding<T, out TBinding, out TAllBinding> where T : class where TBinding : IBinding<T, TBinding, TAllBinding> where TAllBinding : TBinding
    {
        /// <summary>
        /// Registers all base classes (excluding <see cref="object"/>) and all implemented interfaces of <typeparamref name="T"/> as aliases,
        /// except interfaces from the .NET SDK (<see cref="IDisposable"/>, <c>IEquatable&lt;T&gt;</c>, <c>IEnumerable&lt;T&gt;</c> and every other
        /// interface defined in a <c>System</c>, <c>System.*</c>, <c>Microsoft.*</c>, <c>mscorlib</c> or <c>netstandard</c> assembly).
        /// </summary>
        /// <remarks>
        /// Without this call a binding is only resolvable as <typeparamref name="T"/> itself (plus any types added with <c>As</c>).
        /// A .NET SDK interface can still be added explicitly with <c>As</c>; base classes from the .NET SDK are kept.
        /// Chain <c>Except</c> afterwards to remove specific aliases. Calling it more than once has no additional effect.
        /// </remarks>
        /// <returns>The binding instance for fluent chaining, with <c>Except</c> available.</returns>
        [MustUseReturnValue] TAllBinding AsAll();

        /// <summary>
        /// Binds the implementation type to the specified target types (base classes or implemented interfaces).
        /// </summary>
        /// <param name="types">The types (base classes or interfaces) to bind to.</param>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="types"/> is <see langword="null"/>.</exception>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when <paramref name="types"/> contains <see langword="null"/>, contains <see cref="object"/>, or contains a type that is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TBinding As(params Type[] types);

        /// <summary>
        /// Binds the implementation type to the specified target type <typeparamref name="T1"/> (a base class or implemented interface).
        /// </summary>
        /// <typeparam name="T1">The base class or interface type to bind to.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when <typeparamref name="T1"/> is <see cref="object"/> or is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TBinding As<T1>() where T1 : class;

        /// <summary>
        /// Binds the implementation type to the specified target types <typeparamref name="T1"/> and <typeparamref name="T2"/> (base classes or implemented interfaces).
        /// </summary>
        /// <typeparam name="T1">The first base class or interface type to bind to.</typeparam>
        /// <typeparam name="T2">The second base class or interface type to bind to.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when any target type is <see cref="object"/> or is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TBinding As<T1, T2>() where T1 : class where T2 : class;

        /// <summary>
        /// Binds the implementation type to the specified target types <typeparamref name="T1"/>, <typeparamref name="T2"/>, and <typeparamref name="T3"/> (base classes or implemented interfaces).
        /// </summary>
        /// <typeparam name="T1">The first base class or interface type to bind to.</typeparam>
        /// <typeparam name="T2">The second base class or interface type to bind to.</typeparam>
        /// <typeparam name="T3">The third base class or interface type to bind to.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when any target type is <see cref="object"/> or is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TBinding As<T1, T2, T3>() where T1 : class where T2 : class where T3 : class;

        /// <summary>
        /// Binds the implementation type to the specified target types <typeparamref name="T1"/>, <typeparamref name="T2"/>, <typeparamref name="T3"/>, and <typeparamref name="T4"/> (base classes or implemented interfaces).
        /// </summary>
        /// <typeparam name="T1">The first base class or interface type to bind to.</typeparam>
        /// <typeparam name="T2">The second base class or interface type to bind to.</typeparam>
        /// <typeparam name="T3">The third base class or interface type to bind to.</typeparam>
        /// <typeparam name="T4">The fourth base class or interface type to bind to.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when any target type is <see cref="object"/> or is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TBinding As<T1, T2, T3, T4>() where T1 : class where T2 : class where T3 : class where T4 : class;
    }

    /// <summary>
    /// Provides the option to exclude specific aliases after all base types of <typeparamref name="T"/> have been registered with <c>AsAll</c>.
    /// </summary>
    /// <typeparam name="T">The concrete or implementation type being bound.</typeparam>
    /// <typeparam name="TAllBinding">The return type for fluent chaining.</typeparam>
    public interface IExceptBinding<T, out TAllBinding> where T : class
    {
        /// <summary>
        /// Removes the specified types from the aliases registered by <c>AsAll</c>.
        /// </summary>
        /// <remarks>
        /// Base types and interfaces that are not registered as an alias, like <see cref="object"/>, are ignored. <typeparamref name="T"/> itself always stays resolvable.
        /// </remarks>
        /// <param name="types">The alias types to remove.</param>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="types"/> is <see langword="null"/>.</exception>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when <paramref name="types"/> contains <see langword="null"/> or a type that is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TAllBinding Except(params Type[] types);

        /// <summary>
        /// Removes <typeparamref name="T1"/> from the aliases registered by <c>AsAll</c>.
        /// </summary>
        /// <remarks>
        /// Base types and interfaces that are not registered as an alias, like <see cref="object"/>, are ignored. <typeparamref name="T"/> itself always stays resolvable.
        /// </remarks>
        /// <typeparam name="T1">The type to exclude.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when a type to exclude is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TAllBinding Except<T1>() where T1 : class;

        /// <summary>
        /// Removes <typeparamref name="T1"/> and <typeparamref name="T2"/> from the aliases registered by <c>AsAll</c>.
        /// </summary>
        /// <remarks>
        /// Base types and interfaces that are not registered as an alias, like <see cref="object"/>, are ignored. <typeparamref name="T"/> itself always stays resolvable.
        /// </remarks>
        /// <typeparam name="T1">The first type to exclude.</typeparam>
        /// <typeparam name="T2">The second type to exclude.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when a type to exclude is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TAllBinding Except<T1, T2>() where T1 : class where T2 : class;

        /// <summary>
        /// Removes <typeparamref name="T1"/>, <typeparamref name="T2"/>, and <typeparamref name="T3"/> from the aliases registered by <c>AsAll</c>.
        /// </summary>
        /// <remarks>
        /// Base types and interfaces that are not registered as an alias, like <see cref="object"/>, are ignored. <typeparamref name="T"/> itself always stays resolvable.
        /// </remarks>
        /// <typeparam name="T1">The first type to exclude.</typeparam>
        /// <typeparam name="T2">The second type to exclude.</typeparam>
        /// <typeparam name="T3">The third type to exclude.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when a type to exclude is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TAllBinding Except<T1, T2, T3>() where T1 : class where T2 : class where T3 : class;

        /// <summary>
        /// Removes <typeparamref name="T1"/>, <typeparamref name="T2"/>, <typeparamref name="T3"/>, and <typeparamref name="T4"/> from the aliases registered by <c>AsAll</c>.
        /// </summary>
        /// <remarks>
        /// Base types and interfaces that are not registered as an alias, like <see cref="object"/>, are ignored. <typeparamref name="T"/> itself always stays resolvable.
        /// </remarks>
        /// <typeparam name="T1">The first type to exclude.</typeparam>
        /// <typeparam name="T2">The second type to exclude.</typeparam>
        /// <typeparam name="T3">The third type to exclude.</typeparam>
        /// <typeparam name="T4">The fourth type to exclude.</typeparam>
        /// <returns>The binding instance for fluent chaining.</returns>
        /// <exception cref="Exceptions.InvalidArgumentTypeException">Thrown when a type to exclude is not a base class or implemented interface of <typeparamref name="T"/>.</exception>
        [MustUseReturnValue] TAllBinding Except<T1, T2, T3, T4>() where T1 : class where T2 : class where T3 : class where T4 : class;
    }

    /// <summary>
    /// Configures the lifetime and alias options for an existing instance binding.
    /// </summary>
    /// <typeparam name="T">The type of the bound instance.</typeparam>
    public interface IInstanceBinding<T> : IBinding<T, IInstanceBinding<T>, IInstanceAllBinding<T>> where T : class
    {
        /// <summary>
        /// Configures the instance binding as a singleton, ensuring the provided instance is used for all resolutions.
        /// </summary>
        void AsSingleton();
    }

    /// <summary>
    /// Configures the lifetime, pooling, and alias options for a factory-based binding.
    /// </summary>
    /// <typeparam name="T">The type produced by the factory.</typeparam>
    public interface IFactoryBinding<T> : IBinding<T, IFactoryBinding<T>, IFactoryAllBinding<T>> where T : class
    {
        /// <summary>
        /// Configures the binding as a singleton, creating a single shared instance upon resolution.
        /// </summary>
        /// <returns>A warmable binding configuration to allow eager initialization.</returns>
        INonLazyableBinding AsSingleton();

        /// <summary>
        /// Configures the binding to use an object pool for instance reuse.
        /// </summary>
        /// <param name="maxPoolSize">The maximum number of instances to keep in the pool. Defaults to 8.</param>
        /// <param name="poolWarmup">The number of instances to pre-populate in the pool when warmed. Defaults to 1.</param>
        /// <returns>A warmable binding configuration to allow eager pool warm-up.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="maxPoolSize"/> is less than or equal to 0, <paramref name="poolWarmup"/> is less than 0, or <paramref name="poolWarmup"/> is greater than <paramref name="maxPoolSize"/>.</exception>
        INonLazyableBinding AsPooled(int maxPoolSize = 8, int poolWarmup = 1);

        /// <summary>
        /// Configures the binding as transient, creating a new instance on every resolution request.
        /// </summary>
        void AsTransient();

        /// <summary>
        /// Configures the binding as cached, creating and caching a separate instance per injection layer.
        /// </summary>
        void AsCached();
    }

    /// <summary>
    /// An instance binding that has all base types of <typeparamref name="T"/> registered as aliases, allowing specific aliases to be excluded.
    /// </summary>
    /// <typeparam name="T">The type of the bound instance.</typeparam>
    public interface IInstanceAllBinding<T> : IInstanceBinding<T>, IExceptBinding<T, IInstanceAllBinding<T>> where T : class { }

    /// <summary>
    /// A factory binding that has all base types of <typeparamref name="T"/> registered as aliases, allowing specific aliases to be excluded.
    /// </summary>
    /// <typeparam name="T">The type produced by the factory.</typeparam>
    public interface IFactoryAllBinding<T> : IFactoryBinding<T>, IExceptBinding<T, IFactoryAllBinding<T>> where T : class { }

    /// <summary>
    /// Represents a binding configuration that supports eager initialization.
    /// </summary>
    public interface INonLazyableBinding
    {
        /// <summary>
        /// Eagerly initializes or warms up the binding immediately rather than waiting for the first resolution request.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the binding lifetime does not support eager initialization.</exception>
        void NonLazy();
    }
}
