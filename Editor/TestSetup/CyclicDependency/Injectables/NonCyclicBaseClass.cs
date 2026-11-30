#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class NonCyclicBaseClass
{
    [Inject] public readonly NonCyclicLeafService? Leaf;
}
}
