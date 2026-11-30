#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Cached.Injectables;

namespace TestSetup.Cached.Maps
{

public class SimpleCachedMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<CachedService>().AsCached();
    }

    public void Deconstruct() { }
}

public class DisposableCachedMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DisposableCachedService>().AsCached();
    }

    public void Deconstruct() { }
}
}
