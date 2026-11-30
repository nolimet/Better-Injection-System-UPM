#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Injectables;

namespace TestSetup.InjectionTargets
{

public class SimpleMapTarget
{
    [Inject] public readonly TypeA? TypeAField;
    [Inject] public readonly TypeB? TypeBField;
}
}
