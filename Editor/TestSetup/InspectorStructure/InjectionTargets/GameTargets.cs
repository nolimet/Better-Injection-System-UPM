#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.Aliases.Injectables;
using TestSetup.Cached.Injectables;
using TestSetup.Factory.Injectables;
using TestSetup.Injectables;
using TestSetup.InspectorStructure.Injectables;
using TestSetup.Pooled.Injectables;

namespace TestSetup.InspectorStructure.InjectionTargets
{

// Only injects what the core layer of the structure binds, so it can be injected in any layer of it.
public class PlayerController
{
    [Inject] public readonly IInputService? Input;
    [Inject] public readonly IAudioService? Audio;
    [Inject] public readonly ILogService? Log;
}

// Only injects what the core layer of the structure binds, so it can be injected in any layer of it.
public class SaveSlotWidget
{
    [Inject] public readonly ISaveService? Save;
    [Inject] public readonly SessionSettings? Settings;
    [Inject] public readonly ITypeInterface? Legacy;
}

public class HudController
{
    [Inject] public readonly IUiService? Ui;
    [Inject] public readonly ScoreTracker? Score;
    [Inject] public readonly ILogService? Log;
}

public class EnemyWaveController
{
    [Inject] public readonly EnemySpawner? Spawner;
    [Inject] public readonly IPooledService? Pooled;
    [Inject] public readonly IAudioService? Audio;
}

public class WeaponController
{
    [Inject] public readonly Projectile? Projectile;
    [Inject] public readonly IInputService? Input;
}

public class LootChest
{
    [Inject] public readonly CachedService? Cached;
    [Inject] public readonly FactoryConstructedService? Factory;
}

public class AliasedCharacter
{
    [Inject] public readonly ParentClass? Parent;
    [Inject] public readonly IExtraInterface1? Extra;
}
}
