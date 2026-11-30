#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class NonCyclicDependencyMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<NonCyclicLeafService>().AsSingleton();
        container.Bind<NonCyclicBranchServiceA>().AsSingleton();
        container.Bind<NonCyclicBranchServiceB>().AsSingleton();
        container.Bind<NonCyclicDiamondRootService>().AsSingleton();
        container.Bind<NonCyclicBaseClass>().AsSingleton();
        container.Bind<NonCyclicDerivedClass>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
