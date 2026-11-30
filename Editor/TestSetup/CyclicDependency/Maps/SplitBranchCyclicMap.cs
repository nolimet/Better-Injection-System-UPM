#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Maps
{

public class SplitBranchCyclicMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<SplitBranchRootService>().AsSingleton();
        container.Bind<SplitBranchCleanService>().AsSingleton();
        container.Bind<NonCyclicLeafService>().AsSingleton();
        container.Bind<SplitBranchCyclicServiceA>().AsSingleton();
        container.Bind<SplitBranchCyclicServiceB>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
