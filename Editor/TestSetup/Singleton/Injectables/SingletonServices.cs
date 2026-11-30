#nullable enable
using System;
using BetterInjectionSystem;
using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.Singleton.Injectables
{

public class DisposableSingletonService : IDisposable
{
    public int DisposeCount { get; private set; }

    public bool IsDisposed => DisposeCount > 0;

    public void Dispose() => DisposeCount++;
}

/// <summary>
/// A singleton that injects itself when it is created and releases that injection when it is disposed, recording the
/// dependency it still had at that moment.
/// </summary>
public sealed class SelfInjectingSingleton : IDisposable
{
    [Inject] private readonly DisposableSingletonService? _dependency;
    private readonly IInjectedObjectHandle _injection;

    public SelfInjectingSingleton(IInjectionLayerHandle layer) => _injection = Injector.Inject(this, layer);

    public DisposableSingletonService? Dependency => _dependency;

    public DisposableSingletonService? DependencyWhenDisposed { get; private set; }

    public bool DependencyWasDisposedFirst { get; private set; }

    public int DisposeCount { get; private set; }

    public void Dispose()
    {
        DisposeCount++;
        DependencyWhenDisposed = _dependency;
        DependencyWasDisposedFirst = _dependency?.IsDisposed ?? false;
        _injection.Dispose();
    }
}
}
