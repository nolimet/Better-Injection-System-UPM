#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class ThreeNodeCyclicServiceB
{
    [Inject] public readonly ThreeNodeCyclicServiceC? ServiceC;
}
}
