#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class GenericCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<GenericSelfCyclicNode<int>>().AsSingleton();
        container.Bind<GenericCyclicServiceA<string>>().AsSingleton();
        container.Bind<GenericCyclicServiceB<string>>().AsSingleton();
        container.Bind<GenericCleanServiceA<int>>().AsSingleton();
        container.Bind<GenericCleanServiceB<int>>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
