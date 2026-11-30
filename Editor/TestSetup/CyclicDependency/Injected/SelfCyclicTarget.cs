#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class SelfCyclicTarget
{
    [Inject] public readonly DirectSelfCyclicService? Service;
}
}
