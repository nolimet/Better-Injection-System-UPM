#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class DeepChainCyclicTarget
{
    [Inject] public readonly DeepChainServiceA? ServiceA;
}
}
