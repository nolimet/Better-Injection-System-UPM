#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Factory.Injectables;

namespace TestSetup.Factory.InjectionTargets
{

public class FactoryTarget
{
    [Inject] public readonly FactoryConstructedService? Service;
}

public class FactoryInterfaceTarget
{
    [Inject] public readonly IFactoryService? Service;
}
}
