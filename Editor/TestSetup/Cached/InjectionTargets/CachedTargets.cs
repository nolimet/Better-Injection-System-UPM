#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Cached.Injectables;

namespace TestSetup.Cached.InjectionTargets
{

public class CachedTarget
{
    [Inject] public readonly CachedService? Service;
}

public class DisposableCachedTarget
{
    [Inject] public readonly DisposableCachedService? DisposableService;
}

public class CachedInterfaceTarget
{
    [Inject] public readonly ICachedService? Service;
}
}
