#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class CyclicBaseClass
{
    [Inject] public readonly CyclicDerivedClass? Derived;
}
}
