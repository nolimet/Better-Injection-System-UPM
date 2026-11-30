#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class ThreeNodeCyclicServiceA
{
    [Inject] public readonly ThreeNodeCyclicServiceB? ServiceB;
}
}
