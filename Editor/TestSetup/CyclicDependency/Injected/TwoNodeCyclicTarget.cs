#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class TwoNodeCyclicTarget
{
    [Inject] public readonly TwoNodeCyclicServiceA? ServiceA;
}
}
