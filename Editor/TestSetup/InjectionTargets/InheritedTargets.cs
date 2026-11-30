#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Injectables;

namespace TestSetup.InjectionTargets
{

public class BaseType
{
    [Inject] public readonly TypeA? BaseField;
}

public class InheritedTarget : BaseType
{
    [Inject] public readonly TypeB? InheritedField;
}
}
