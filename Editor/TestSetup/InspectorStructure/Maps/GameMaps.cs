#nullable enable
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;
using TestSetup.Aliases.Injectables;
using TestSetup.Factory.Injectables;
using TestSetup.Injectables;
using TestSetup.InspectorStructure.Injectables;
using TestSetup.Pooled.Injectables;

namespace TestSetup.InspectorStructure.Maps
{

public class CoreServicesMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<ConsoleLogService>().As<ILogService>().AsSingleton().NonLazy();
        container.Bind<LocalSaveService>().As<ISaveService>().AsCached();
        container.Bind<KeyboardInputService>().As<IInputService>().AsSingleton();
        container.Bind<AudioService>().AsAll().AsSingleton();
    }

    public void Deconstruct() { }
}

public class LegacyTypesMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<TypeA>().AsSingleton();
        container.Bind<TypeB>().AsTransient();
        container.Bind<TypeWithInterface>().As<ITypeInterface>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class SessionMap : IInjectionMap
{
    private readonly SessionSettings _settings;

    public SessionMap(SessionSettings settings)
    {
        _settings = settings;
    }

    public void Construct(DiContainer container)
    {
        container.Bind(_settings).AsSingleton();
    }

    public void Deconstruct() { }
}

public class GameplayMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<ScoreTracker>().AsSingleton();
        container.Bind<EnemySpawner>().AsTransient();
        container.Bind(() => new PooledService("enemy")).As<IPooledService>().AsPooled(16, 4);
    }

    public void Deconstruct() { }
}

public class WeaponsMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind(() => new Projectile()).AsPooled(32, 8).NonLazy();
    }

    public void Deconstruct() { }
}

public class UiMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<HudService>().As<IUiService>().AsSingleton();
        container.Bind(() => new DisposableFactoryService("hud")).AsCached();
    }

    public void Deconstruct() { }
}

public class CharacterAliasMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<DerivedClass>().AsAll().Except<IExtraInterface3, IExtraInterface4>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class MutedAudioMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<MutedAudioService>().As<IAudioService>().AsSingleton();
    }

    public void Deconstruct() { }
}

public class GamepadInputMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<GamepadInputService>().As<IInputService>().AsTransient();
    }

    public void Deconstruct() { }
}
}
