#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Injectables;

namespace TestSetup.Maps
{

public class SimpleMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();
        container.Bind<TypeB>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
