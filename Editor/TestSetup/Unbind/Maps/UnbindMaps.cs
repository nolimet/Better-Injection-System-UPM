#nullable enable
using System.Collections.Generic;
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Injectables;
using TestSetup.Pooled.Injectables;

namespace TestSetup.Unbind.Maps
{

public class UnbindSingleMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();
        container.Bind<TypeB>().AsSingleton();
        container.UnBind<TypeA>();
    }

    public void Deconstruct() { }
}

public class UnbindAllMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();
        container.UnBind<TypeA>();
    }

    public void Deconstruct() { }
}

public class UnbindAndRebindMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();
        container.UnBind<TypeA>();
        container.Bind<TypeA>().AsTransient();
        container.Bind<TypeB>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class UnbindWithAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeWithInterface>().As<ITypeInterface>().AsSingleton();
        container.UnBind<TypeWithInterface>();
        container.Bind<TypeB>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class UnbindNonExistentMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();
        container.UnBind<TypeB>();
    }

    public void Deconstruct() { }
}

public class UnbindWarmedUpPooledMap : IInjectionMap
{
    public List<DisposablePooledService> CreatedInstances { get; } = new();

    public void Construct(DiContainer container)
    {
        container.Bind(() =>
        {
            var inst = new DisposablePooledService();
            CreatedInstances.Add(inst);
            return inst;
        }).AsPooled(maxPoolSize: 2, poolWarmup: 2).NonLazy();

        container.UnBind<DisposablePooledService>();
        container.Bind<TypeA>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class UnbindOutsideConstructMap : IInjectionMap
{
    public DiContainer? EscapedContainer { get; private set; }

    public void Construct(DiContainer container)
    {
        EscapedContainer = container;
        container.Bind<TypeA>().AsSingleton();
    }

    public void Deconstruct() { }
}
}
