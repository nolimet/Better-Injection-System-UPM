#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Pooled.Injectables;

namespace TestSetup.Pooled.Maps
{

public class DefaultPooledMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind(() => new PooledService()).AsPooled();
    }

    public void Deconstruct() { }
}

public class CustomCapacityPooledMap : IInjectionMap
{
    private readonly int _maxPoolSize;
    private readonly int _poolWarmup;

    public CustomCapacityPooledMap() : this(4, 2) { }

    public CustomCapacityPooledMap(int maxPoolSize, int poolWarmup)
    {
        _maxPoolSize = maxPoolSize;
        _poolWarmup = poolWarmup;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(() => new PooledService()).AsPooled(_maxPoolSize, _poolWarmup);
    }

    public void Deconstruct() { }
}

public class WarmupNonLazyPooledMap : IInjectionMap
{
    private readonly int _maxPoolSize;
    private readonly int _poolWarmup;

    public WarmupNonLazyPooledMap() : this(5, 3) { }

    public WarmupNonLazyPooledMap(int maxPoolSize, int poolWarmup)
    {
        _maxPoolSize = maxPoolSize;
        _poolWarmup = poolWarmup;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(() => new PooledService()).AsPooled(_maxPoolSize, _poolWarmup).NonLazy();
    }

    public void Deconstruct() { }
}

public class DisposablePooledMap : IInjectionMap
{
    private readonly int _maxPoolSize;
    private readonly int _poolWarmup;

    public DisposablePooledMap() : this(2, 1) { }

    public DisposablePooledMap(int maxPoolSize, int poolWarmup)
    {
        _maxPoolSize = maxPoolSize;
        _poolWarmup = poolWarmup;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(() => new DisposablePooledService()).AsPooled(_maxPoolSize, _poolWarmup);
    }

    public void Deconstruct() { }
}

public class AliasedPooledMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind(() => new AliasedPooledService()).As<IPooledService>().AsPooled();
    }

    public void Deconstruct() { }
}

public class MultiBindingPooledMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind(() => new PooledService("serviceA")).AsPooled();
        container.Bind(() => new DisposablePooledService()).AsPooled();
    }

    public void Deconstruct() { }
}
}
