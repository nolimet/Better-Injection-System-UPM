#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.ReleaseErrors;
using TestSetup.Singleton.Injectables;

namespace TestSetup.Singleton.Maps
{

public class DisposableSingletonMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DisposableSingletonService>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class NonLazyDisposableSingletonMap : IInjectionMap
{
    public DisposableSingletonService? Created { get; private set; }

    public void Construct(DiContainer container)
    {
        container.Bind(() => Created = new DisposableSingletonService()).AsSingleton().NonLazy();
    }

    public void Deconstruct() { }
}

/// <summary>A self injecting singleton bound after the singleton it depends on, both in this map.</summary>
public class SelfInjectingSingletonMap : IInjectionMap
{
    private readonly IInjectionLayerHandle _layer;

    public SelfInjectingSingletonMap(IInjectionLayerHandle layer) => _layer = layer;

    public void Construct(DiContainer container)
    {
        container.Bind<DisposableSingletonService>().AsSingleton();
        container.Bind(() => new SelfInjectingSingleton(_layer)).AsSingleton();
    }

    public void Deconstruct() { }
}

/// <summary>A singleton that throws from Dispose next to one that doesn't.</summary>
public class ThrowingSingletonMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DisposableSingletonService>().AsSingleton();
        container.Bind<ThrowingDisposableService>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
