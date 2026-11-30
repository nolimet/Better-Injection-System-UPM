#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

/// <summary>Binds <see cref="ICyclicInterfaceB" /> to an implementation without dependencies, shadowing the cyclic one of <see cref="InterfaceCyclicMap" />.</summary>
public class CleanInterfaceBMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<CleanInterfaceBImplementation>().As<ICyclicInterfaceB>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
