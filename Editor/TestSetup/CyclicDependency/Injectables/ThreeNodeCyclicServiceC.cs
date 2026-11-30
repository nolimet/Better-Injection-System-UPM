#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class ThreeNodeCyclicServiceC
{
    [Inject] public readonly ThreeNodeCyclicServiceA? ServiceA;
}
}
