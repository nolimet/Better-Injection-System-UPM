#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class InheritedCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<CyclicBaseClass>().AsSingleton();
        container.Bind<CyclicDerivedClass>().AsSingleton();
        container.Bind<InheritedIndirectCycleBase>().AsSingleton();
        container.Bind<InheritedIndirectCycleDerived>().AsSingleton();
        container.Bind<InheritedIndirectCycleService>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
