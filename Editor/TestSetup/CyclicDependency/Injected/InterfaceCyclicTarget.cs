#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class InterfaceCyclicTarget
{
    [Inject] public readonly ICyclicInterfaceA? ServiceA;
}

public class InterfaceCleanTarget
{
    [Inject] public readonly ICleanInterface? CleanService;
}
}
