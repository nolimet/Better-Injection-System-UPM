#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Singleton.Injectables;

namespace TestSetup.Singleton.InjectionTargets
{

public class DisposableSingletonTarget
{
    [Inject] public readonly DisposableSingletonService? Service;
}
}
