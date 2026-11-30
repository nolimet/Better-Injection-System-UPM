#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class TwoNodeCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TwoNodeCyclicServiceA>().AsSingleton();
        container.Bind<TwoNodeCyclicServiceB>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
