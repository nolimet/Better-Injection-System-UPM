#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Injectables;

namespace TestSetup.InspectorSnapshot
{

/// <summary>Asks for <see cref="TypeA"/> only, so the injection snapshot tests can tell the instances of several targets apart.</summary>
public class TypeATarget
{
    [Inject] public readonly TypeA? Value;
}

/// <summary>Asks for an interface, so it is resolved through an alias of <see cref="TypeWithInterface"/>.</summary>
public class InterfaceTarget
{
    [Inject] public readonly ITypeInterface? Value;
}
}
