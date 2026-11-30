#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class InterfaceCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<InterfaceCyclicImplementationA>().As<ICyclicInterfaceA>().AsSingleton();
        container.Bind<InterfaceCyclicImplementationB>().As<ICyclicInterfaceB>().AsSingleton();
        container.Bind<CleanInterfaceImplementation>().As<ICleanInterface>().AsSingleton();
        container.Bind<NonCyclicLeafService>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
