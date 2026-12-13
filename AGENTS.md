# Better Injection System: instructions for AI agents

You are working in a project that uses the Unity package `com.nolimet.betterinjectionsystem`, a strict, layered
dependency injection system. This file tells you how to write code that uses it. The [README](README.md) is the
reference for people; the pages in [`Documentation~`](Documentation~/README.md) explain how it works in depth.

## It is not the container you know

This is **not** Zenject, Extenject, VContainer, Reflex or Microsoft.Extensions.DependencyInjection. Their APIs
(`Container.Resolve<T>()`, `Bind<IFoo>().To<Foo>()`, `FromInstance`, `AsSingle`, `[Inject] void Construct(...)`,
installers, `IServiceCollection`, `LifetimeScope`) don't exist here. Don't guess an API: every public member is listed
below or in the [README](README.md).

## Rules

1. **Field injection only.** `Injector.Inject(target, layer)` sets the fields marked `[Inject]`
   (`BetterInjectionSystem.Attributes`): public, private, `readonly` and inherited ones. Constructors, properties and
   methods are never injected.
2. **The container never injects what it creates.** `Bind<T>()` calls `new T()` and a factory binding calls your
   factory; neither one sets the result's `[Inject]` fields. Pass dependencies through a factory
   (`Bind(() => new Enemy(sounds))`), or let the object call `Injector.Inject(this, layer)` itself.
3. **Everything is static.** `Injector` and `InjectionLayerManager` are static facades over one process-wide container.
   The `DiContainer` passed to `IInjectionMap.Construct` is only for `Bind` and `UnBind` during that call. Never store it.
4. **Every call returns a handle. Keep it and dispose it.** Disposing a handle undoes the call. In a `MonoBehaviour`,
   store it in a field and dispose it in `OnDestroy`; for short use, `using`. Never discard one (analyzer BIS004,
   BIS006, BIS008, BIS013).
5. **Every binding needs a lifetime**: `AsSingleton()`, `AsTransient()`, `AsCached()` or `AsPooled(max, warmup)`.
   `Bind(instance)` takes `AsSingleton()` only. A binding without one fails the map registration.
6. **A binding resolves only as its own type unless aliased.** `Bind<FileSave>()` does not make `ISave` resolvable:
   add `.As<ISave>()` or `.AsAll()` before the lifetime. Types match exactly; there is no collection or generic
   resolution. `AsAll()` skips .NET SDK interfaces (`IDisposable`, `IEnumerable<T>`...); add one with `As<T>()`.
7. **Injection is all-or-nothing.** If one `[Inject]` field can't be resolved, nothing is set and one
   `InjectionFailedException` lists every missing field.
8. **`[Inject]` fields are `private readonly` without an initializer** (BIS012, BIS003). The analyzer removes the
   compiler's "never assigned" warnings for them; don't add `= null!` or `#pragma`.
9. **Never dispose the root layer handle.** It throws. `InjectionLayerManager.ClearRootLayer()` resets everything.
10. **One class per map.** Don't write a generic map built from construct/deconstruct delegates outside unit tests.
    Register a map instance once: registering it again before its handle is disposed throws
    `MapAlreadyRegisteredException`. Don't bind one type twice on one layer (a warning says so, the last registered
    wins); override on a child layer instead.
11. **Inject from the layer the object belongs to.** A layer sees its own and its parents' bindings, never its
    children's.

## The API in one place

```csharp
using BetterInjectionSystem;              // Injector, InjectionLayerManager, DiContainer
using BetterInjectionSystem.Attributes;   // [Inject]
using BetterInjectionSystem.Interfaces;   // IInjectionMap, the handle interfaces, IFallbackResolver

// Layers
IInjectionLayerHandle root  = InjectionLayerManager.GetRootLayer();          // never Dispose() this one
IInjectionLayerHandle level = InjectionLayerManager.AddLayer(root, "Level");  // name optional, unique
InjectionLayerManager.GetLayer("Level");                                      // null when missing
InjectionLayerManager.TryGetLayer("Level", out var found);
InjectionLayerManager.ClearRootLayer();                                       // resets the whole container

// Maps
public sealed class LevelMap : IInjectionMap
{
    private readonly LevelSettings _settings;
    public LevelMap(LevelSettings settings) => _settings = settings;

    public void Construct(DiContainer container)
    {
        container.Bind<ScoreService>().AsSingleton();                         // new ScoreService()
        container.Bind<FileSave>().As<ISave>().AsSingleton();                 // resolvable as FileSave and ISave
        container.Bind(() => new Enemy("Grunt")).AsPooled(16, 4).NonLazy();   // factory, pool warmed up on registration
        container.Bind(_settings).AsSingleton();                              // an existing instance
    }

    public void Deconstruct() { }
}
IInjectionMapHandle map = Injector.RegisterMap(new LevelMap(settings), level); // RegisterMap<T>(level) for new T()

// Injection and resolving
IInjectedObjectHandle injection = Injector.Inject(target, level);
IInjectedObjectHandle deferred  = Injector.DeferInjection(target, level, callback: () => { }, onFailed: e => { });
using (IInjectionInstanceHandle<ScoreService> handle = Injector.ResolveHandle<ScoreService>(level))
    handle.GetInstance().Add(10);
bool bound = Injector.LayerContainsType<ScoreService>(level);                // bindings only, not the fallback resolver
```

`ResolveHandle<T>` and `Inject<T>` take reference types only. Every handle has `IsExtinguished`; using a disposed handle
throws `ExtinguishedHandleException`, disposing it again does nothing.

## Unity in short

```csharp
// A map component: registers itself, removed with its GameObject
[DefaultExecutionOrder(-2000)]   // before the components that inject from this layer
public class GameMap : MonoBehaviour, IInjectionMap
{
    [SerializeField] private GameSettings _settings;
    private IInjectionMapHandle _map;

    private void Awake() => _map = Injector.RegisterMap(this, InjectionLayerManager.GetRootLayer());
    public void Construct(DiContainer container) => container.Bind(_settings).AsSingleton();
    public void Deconstruct() { }
    private void OnDestroy() => _map.Dispose();
}

// A component that gets injected
public class PlayerMover : MonoBehaviour
{
    [Inject] private readonly InputService _input;
    private IInjectedObjectHandle _injection;

    private void Awake() => _injection = Injector.Inject(this, InjectionLayerManager.GetRootLayer());
    private void OnDestroy() => _injection.Dispose();
}
```

- `MonoBehaviour`s and `ScriptableObject`s can't be created by `Bind<T>()`: bind them with `Bind(instance).AsSingleton()`.
- When a component may wake up before its map, use `DeferInjection` or an earlier `[DefaultExecutionOrder]` on the map.
- A scene or level gets a child layer (created and disposed by its map component), so its bindings and injections go
  away with it.
- With domain reload disabled the static container survives play sessions: call `ClearRootLayer()` at startup.

## Where to look

| Need | Read |
|---|---|
| How it works, in order | [`Documentation~/README.md`](Documentation~/README.md) and its numbered pages |
| Wrong code that looks right, with the fix | [`Documentation~/10-Common-Mistakes.md`](Documentation~/10-Common-Mistakes.md) |
| Every feature and what throws | [`README.md`](README.md) |
| An analyzer diagnostic (BIS001–BIS014, BISS001–BISS002) | [`Documentation~/Analyzers.md`](Documentation~/Analyzers.md) |
| A working example per feature | the samples in `Samples~/`, each with a README |

## Skills

Task-focused instructions in the [Agent Skills](https://agentskills.io) format are in `Skills~/`:

| Skill | Use it to |
|---|---|
| [`bis-maps-and-bindings`](Skills~/bis-maps-and-bindings/SKILL.md) | write or change a map: bindings, lifetimes, aliases, map components |
| [`bis-injecting-objects`](Skills~/bis-injecting-objects/SKILL.md) | inject a class or component, resolve a value, defer an injection, handle handles |
| [`bis-layers-and-scenes`](Skills~/bis-layers-and-scenes/SKILL.md) | structure layers for scenes and levels, override bindings, tear down |
| [`bis-troubleshooting`](Skills~/bis-troubleshooting/SKILL.md) | fix an exception or an analyzer diagnostic of the injection system |
| [`bis-fallback-migration`](Skills~/bis-fallback-migration/SKILL.md) | migrate from another DI container or service locator with a fallback resolver |

Agents only load skills from the project, not from a package. **Window > Better Injection System > Install Agent
Skills** copies them into the project's `.claude/skills/` (*For Claude Code*) or `.agents/skills/` (*For Other Agents*).
Install them again after updating the package; each installed `SKILL.md` names the package version it came from
(`metadata.package-version`).
