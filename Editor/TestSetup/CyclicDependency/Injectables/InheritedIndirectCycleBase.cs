#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class InheritedIndirectCycleBase
{
    [Inject] public readonly InheritedIndirectCycleService? Service;
}
}
