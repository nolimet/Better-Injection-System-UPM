#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class InheritedIndirectCycleService
{
    [Inject] public readonly InheritedIndirectCycleDerived? Derived;
}
}
