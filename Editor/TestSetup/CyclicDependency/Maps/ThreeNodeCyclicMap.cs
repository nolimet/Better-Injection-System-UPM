#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class ThreeNodeCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<ThreeNodeCyclicServiceA>().AsSingleton();
        container.Bind<ThreeNodeCyclicServiceB>().AsSingleton();
        container.Bind<ThreeNodeCyclicServiceC>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
