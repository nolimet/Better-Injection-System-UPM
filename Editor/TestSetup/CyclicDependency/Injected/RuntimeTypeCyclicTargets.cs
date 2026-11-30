#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injected
{

/// <summary>A base type without any cycle, so only the runtime type of the target tells whether it is cyclic.</summary>
public class AcyclicTargetBase { }

/// <summary>Injects itself, but can be held as the acyclic <see cref="AcyclicTargetBase" />.</summary>
public class SelfCyclicDerivedTarget : AcyclicTargetBase
{
    [Inject] public readonly SelfCyclicDerivedTarget? Self;
}
}
