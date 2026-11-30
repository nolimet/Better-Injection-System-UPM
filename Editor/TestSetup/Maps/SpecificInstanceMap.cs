#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.Maps
{

public class SpecificInstanceMap<T> : IInjectionMap where T : class
{
    private readonly T _typeAInstance;

    public SpecificInstanceMap(T typeAInstance)
    {
        _typeAInstance = typeAInstance;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(_typeAInstance).AsSingleton();
    }

    public void Deconstruct() { }
}
}
