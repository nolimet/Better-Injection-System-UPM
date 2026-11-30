#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Pooled.Injectables;

namespace TestSetup.Pooled.InjectionTargets
{

public class PooledTarget
{
    [Inject]
    public readonly PooledService? Service;
}

public class AliasedPooledTarget
{
    [Inject]
    public readonly IPooledService? Service;
}

public class MultiplePooledTarget
{
    [Inject]
    public readonly PooledService? Service1;

    [Inject]
    public readonly PooledService? Service2;
}
}
