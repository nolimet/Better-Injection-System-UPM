#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.Maps
{

public class EmptyMap : IInjectionMap
{
    public void Construct(DiContainer container) { }

    public void Deconstruct() { }
}
}
