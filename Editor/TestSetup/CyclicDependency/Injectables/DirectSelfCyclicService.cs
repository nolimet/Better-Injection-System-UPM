#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class DirectSelfCyclicService
{
    [Inject] public readonly DirectSelfCyclicService? Self;
}
}
