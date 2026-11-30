#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class TwoNodeCyclicServiceB
{
    [Inject] public readonly TwoNodeCyclicServiceA? ServiceA;
}
}
