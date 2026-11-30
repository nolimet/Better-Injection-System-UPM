#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class InheritedNonCyclicTarget : NonCyclicBaseClass
{
    [Inject] public readonly NonCyclicBranchServiceB? Branch;
}
}
