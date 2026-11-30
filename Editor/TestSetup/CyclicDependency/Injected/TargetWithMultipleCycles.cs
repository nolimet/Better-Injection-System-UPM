#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class TargetWithMultipleCycles
{
    [Inject] public readonly DirectSelfCyclicService? SelfService;
    [Inject] public readonly TwoNodeCyclicServiceA? TwoNodeService;
}
}
