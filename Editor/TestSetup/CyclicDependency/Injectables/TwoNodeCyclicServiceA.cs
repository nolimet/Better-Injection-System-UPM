#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class TwoNodeCyclicServiceA
{
    [Inject] public readonly TwoNodeCyclicServiceB? ServiceB;
}
}
