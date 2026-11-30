#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Factory.Injectables;

namespace TestSetup.Factory.Maps
{

public class ParameterizedFactoryMap : IInjectionMap
{
    private readonly string _id;
    private readonly int _value;

    public ParameterizedFactoryMap() : this("default", 42) { }

    public ParameterizedFactoryMap(string id, int value)
    {
        _id = id;
        _value = value;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(() => new FactoryConstructedService(_id, _value)).AsSingleton();
    }

    public void Deconstruct() { }
}
}
