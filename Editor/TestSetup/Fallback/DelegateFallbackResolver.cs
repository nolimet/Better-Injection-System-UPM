#nullable enable
using System;
using System.Collections.Generic;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.Fallback
{

/// <summary>
/// A fallback resolver whose answers are supplied by the test, for misbehaving fallbacks (returning <c>null</c>, the wrong type, throwing)
/// that the <see cref="LegacyServiceLocator"/> never is.
/// </summary>
public sealed class DelegateFallbackResolver : IFallbackResolver
{
    private readonly Func<Type, bool> _canResolve;
    private readonly Func<Type, object?> _resolve;

    /// <summary>Every <see cref="Release"/> call, in order.</summary>
    public List<(Type type, object instance)> Released { get; } = new();

#pragma warning disable CS0067 // Never raised, these fallbacks do not release anything themselves
    public event Action<object>? ForceReleased;
#pragma warning restore CS0067

    public DelegateFallbackResolver(Func<Type, bool> canResolve, Func<Type, object?> resolve)
    {
        _canResolve = canResolve;
        _resolve = resolve;
    }

    public bool CanResolve(Type type) => _canResolve(type);

    public object Resolve(Type type) => _resolve(type)!;

    public void Release(Type type, object instance) => Released.Add((type, instance));
}
}
