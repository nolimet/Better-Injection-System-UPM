#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class NonCyclicDerivedClass : NonCyclicBaseClass
{
    [Inject] public readonly NonCyclicBranchServiceA? Branch;
}
}
