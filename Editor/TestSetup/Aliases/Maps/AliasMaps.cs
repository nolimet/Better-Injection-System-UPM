#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Aliases.Injectables;
using TestSetup.Injectables;

namespace TestSetup.Aliases.Maps
{

public class SingleBaseClassAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<ParentClass>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class TwoBaseClassesAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<ParentClass, GrandparentClass>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class ThreeBaseClassesAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<ParentClass, GrandparentClass, GreatGrandparentClass>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class FourBaseClassesAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<ParentClass, GrandparentClass, GreatGrandparentClass, AncestorClass>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class ParamsArrayAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As(typeof(ParentClass), typeof(IParentInterface)).AsSingleton();
    }

    public void Deconstruct() { }
}

public class SingleInterfaceAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<IParentInterface>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class TwoInterfacesAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<IExtraInterface1, IExtraInterface2>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class ThreeInterfacesAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<IExtraInterface1, IExtraInterface2, IExtraInterface3>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class FourInterfacesAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<IExtraInterface1, IExtraInterface2, IExtraInterface3, IExtraInterface4>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class ChainedAliasesMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<IExtraInterface1>().As<ParentClass>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class InterfaceAliasSingletonMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeWithInterface>().As<ITypeInterface>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class InterfaceAliasTransientMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeWithInterface>().As<ITypeInterface>().AsTransient();
    }

    public void Deconstruct() { }
}

public class MultipleAliasesSingletonMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<ParentClass, IParentInterface>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class MultipleAliasesTransientMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().As<ParentClass, IParentInterface>().AsTransient();
    }

    public void Deconstruct() { }
}

public class SpecificInstanceAliasMap : IInjectionMap
{
    private readonly DerivedClass _instance;

    public SpecificInstanceAliasMap(DerivedClass instance)
    {
        _instance = instance;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(_instance).As<ParentClass, IParentInterface>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class SingleInterfaceInstanceAliasMap<TConcrete> : IInjectionMap where TConcrete : class, IParentInterface
{
    private readonly TConcrete _instance;

    public SingleInterfaceInstanceAliasMap(TConcrete instance)
    {
        _instance = instance;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(_instance).As<IParentInterface>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
