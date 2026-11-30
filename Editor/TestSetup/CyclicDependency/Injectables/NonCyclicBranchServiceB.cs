#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class NonCyclicBranchServiceB
{
    [Inject] public readonly NonCyclicLeafService? LeafService;
}
}
