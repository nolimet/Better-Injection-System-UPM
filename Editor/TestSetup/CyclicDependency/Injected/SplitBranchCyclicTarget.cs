#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class SplitBranchCyclicTarget
{
    [Inject] public readonly SplitBranchRootService? Root;
}
}
