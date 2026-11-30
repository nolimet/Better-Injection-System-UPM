#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class NonCyclicDiamondRootService
{
    [Inject] public readonly NonCyclicBranchServiceA? BranchA;
    [Inject] public readonly NonCyclicBranchServiceB? BranchB;
}
}
