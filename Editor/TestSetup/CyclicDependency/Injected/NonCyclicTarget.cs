#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class NonCyclicTarget
{
    [Inject] public readonly NonCyclicDiamondRootService? Root;
}
}
