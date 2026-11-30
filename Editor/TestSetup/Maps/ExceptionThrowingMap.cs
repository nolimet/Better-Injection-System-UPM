#nullable enable
using System;
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Injectables;

namespace TestSetup.Maps
{

public class ExceptionThrowingMap : IInjectionMap
{
    private readonly bool _throwOnConstruct;
    private readonly bool _throwOnDeconstruct;

    public ExceptionThrowingMap(bool throwOnConstruct, bool throwOnDeconstruct)
    {
        _throwOnConstruct = throwOnConstruct;
        _throwOnDeconstruct = throwOnDeconstruct;
    }

    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();

        if (_throwOnConstruct) throw new Exception("It just failed :) in Construct");
    }

    public void Deconstruct()
    {
        if (_throwOnDeconstruct) throw new Exception("It just failed :) in Deconstruct");
    }
}
}
