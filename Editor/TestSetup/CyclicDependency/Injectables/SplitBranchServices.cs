#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class SplitBranchRootService
{
    [Inject] public readonly SplitBranchCleanService? CleanBranch;
    [Inject] public readonly SplitBranchCyclicServiceA? CyclicBranch;
}

public class SplitBranchCleanService
{
    [Inject] public readonly NonCyclicLeafService? Leaf;
}

public class SplitBranchCyclicServiceA
{
    [Inject] public readonly SplitBranchCyclicServiceB? ServiceB;
}

public class SplitBranchCyclicServiceB
{
    [Inject] public readonly SplitBranchCyclicServiceA? ServiceA;
}
}
