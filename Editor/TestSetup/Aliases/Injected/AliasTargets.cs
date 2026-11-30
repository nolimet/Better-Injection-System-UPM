#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Aliases.Injectables;

namespace TestSetup.Aliases.Injected
{

public class SingleInterfaceAliasTarget
{
    [Inject] public readonly IParentInterface? ParentInterfaceField;
}

public class SingleBaseClassAliasTarget
{
    [Inject] public readonly ParentClass? BaseClassField;
}

public class MultiAliasInjectionTarget
{
    [Inject] public readonly IExtraInterface1? Interface1;
    [Inject] public readonly IExtraInterface2? Interface2;
}
}
