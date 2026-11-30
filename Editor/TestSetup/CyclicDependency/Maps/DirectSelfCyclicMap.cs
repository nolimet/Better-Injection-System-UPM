#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class DirectSelfCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DirectSelfCyclicService>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
