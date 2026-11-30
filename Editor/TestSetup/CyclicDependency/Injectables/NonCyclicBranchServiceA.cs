#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class NonCyclicBranchServiceA
{
    [Inject] public readonly NonCyclicLeafService? LeafService;
}
}
