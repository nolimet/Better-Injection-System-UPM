#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.Fallback
{

/// <summary>
/// Marks a class the <see cref="LegacyServiceLocator"/> conjures up on demand.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
[UnityEngine.Scripting.Preserve]
public sealed class LegacyInjectableAttribute : Attribute
{
    /// <summary>Whether the instance is thrown away once nobody references it anymore, so the next resolve conjures up a new one.</summary>
    public bool AutoRelease { get; }

    public LegacyInjectableAttribute(bool autoRelease = true) => AutoRelease = autoRelease;
}

/// <summary>
/// A crude (and slightly cursed) stand-in for an old injection system that is being replaced, plugged in as the fallback resolver.
/// <list type="bullet">
/// <item>Any class marked <see cref="LegacyInjectableAttribute"/> is created through reflection the first time it is asked for, and shared from then on.</item>
/// <item><see cref="RegisterInstance{T}"/> hands out a specific instance for a type, such an instance is never released automatically.</item>
/// <item>It counts references: <c>Resolve</c> adds one, <c>Release</c> removes one. An auto released instance is forgotten once the count reaches zero.</item>
/// <item><see cref="ForceRelease"/> forgets an instance while it may still be used, and tells the injector through <see cref="ForceReleased"/>.</item>
/// </list>
/// It records every call, so tests can check what the injector asked of it.
/// </summary>
public sealed class LegacyServiceLocator : IFallbackResolver
{
    private readonly Dictionary<Type, object> _conjured = new();
    private readonly Dictionary<Type, object> _registered = new();
    private readonly Dictionary<object, int> _referenceCounts = new(ReferenceComparer.Instance);

    /// <summary>Every type <see cref="Resolve"/> was called with, in order.</summary>
    public List<Type> Resolved { get; } = new();

    /// <summary>Every <see cref="Release"/> call, in order.</summary>
    public List<(Type type, object instance)> Released { get; } = new();

    public event Action<object>? ForceReleased;

    /// <summary>Whether the injector is listening to <see cref="ForceReleased"/>.</summary>
    public bool HasForceReleasedSubscribers => ForceReleased != null;

    /// <summary>Hands out <paramref name="instance"/> whenever <typeparamref name="T"/> is asked for, until it is force released.</summary>
    public void RegisterInstance<T>(T instance) where T : class => _registered[typeof(T)] = instance;

    public bool CanResolve(Type type) => _registered.ContainsKey(type) || IsConjurable(type);

    public object Resolve(Type type)
    {
        Resolved.Add(type);

        if (!_registered.TryGetValue(type, out var instance) && !_conjured.TryGetValue(type, out instance))
            _conjured[type] = instance = Activator.CreateInstance(type)!;

        _referenceCounts[instance] = GetReferenceCount(instance) + 1;
        return instance;
    }

    public void Release(Type type, object instance)
    {
        Released.Add((type, instance));

        var count = GetReferenceCount(instance) - 1;
        if (count > 0)
        {
            _referenceCounts[instance] = count;
            return;
        }

        _referenceCounts.Remove(instance);
        if (IsAutoReleased(instance)) Forget(instance);
    }

    /// <summary>Forgets <paramref name="instance"/> while it may still be referenced, and tells the injector to let go of it as well.</summary>
    public void ForceRelease(object instance)
    {
        Forget(instance);
        _referenceCounts.Remove(instance);
        ForceReleased?.Invoke(instance);
    }

    /// <summary>The number of references the injector currently holds to <paramref name="instance"/>.</summary>
    public int GetReferenceCount(object instance) => _referenceCounts.TryGetValue(instance, out var count) ? count : 0;

    /// <summary>The instance that would be handed out for <paramref name="type"/> right now, <c>null</c> when none has been conjured up or registered.</summary>
    public object? Peek(Type type) => _registered.TryGetValue(type, out var instance) || _conjured.TryGetValue(type, out instance) ? instance : null;

    private static bool IsConjurable(Type type) =>
        type is { IsClass: true, IsAbstract: false } && type.GetCustomAttribute<LegacyInjectableAttribute>() != null && type.GetConstructor(Type.EmptyTypes) != null;

    private bool IsAutoReleased(object instance) =>
        !_registered.ContainsValue(instance) && instance.GetType().GetCustomAttribute<LegacyInjectableAttribute>() is { AutoRelease: true };

    private void Forget(object instance)
    {
        Remove(_conjured);
        Remove(_registered);
        return;

        void Remove(Dictionary<Type, object> instances)
        {
            foreach (var type in new List<Type>(instances.Keys))
                if (ReferenceEquals(instances[type], instance))
                    instances.Remove(type);
        }
    }

    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
}
