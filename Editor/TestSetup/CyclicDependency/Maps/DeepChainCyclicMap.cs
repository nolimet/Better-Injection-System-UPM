#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class DeepChainCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DeepChainServiceA>().AsSingleton();
        container.Bind<DeepChainServiceB>().AsSingleton();
        container.Bind<DeepChainServiceC>().AsSingleton();
        container.Bind<DeepChainServiceD>().AsSingleton();
        container.Bind<DeepChainServiceE>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
