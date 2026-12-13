---
name: bis-maps-and-bindings
description: Writes and changes Better Injection System maps (IInjectionMap) and their bindings, lifetimes and aliases, including MonoBehaviour map components. Use when registering services, choosing a lifetime (singleton, transient, cached, pooled), binding interfaces, scene objects or ScriptableObjects, or composing maps in a Unity project that uses com.nolimet.betterinjectionsystem.
metadata:
  package-version: "0.3.3"
---

# Maps and bindings

A map is a class implementing `IInjectionMap`. It binds types in `Construct` and is registered on a layer with
`Injector.RegisterMap`, where it stays until its handle is disposed. It is not an installer that runs once.

## Write a map

```csharp
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;

public sealed class GameMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<ScoreService>().AsSingleton();
        container.Bind<FileSaveSystem>().As<ISaveSystem>().AsSingleton();
        container.Bind(() => new Logger("Game")).AsTransient();
    }

    public void Deconstruct() { }   // undo what Construct did outside the container, if anything
}

IInjectionMapHandle mapHandle = Injector.RegisterMap<GameMap>(layer);   // keep it, dispose it to remove the map
```

Checklist for every map:

1. Every binding ends with a lifetime. `Bind<T>()` alone fails the registration with an `InvalidBindingException`.
2. Aliases come before the lifetime: `Bind<Foo>().As<IFoo>().AsSingleton()`.
3. The map has at least one binding; an empty map is rejected.
4. `Bind`/`UnBind` are only called inside `Construct`, on the container passed in. Never store the container.
5. One named class per map, with its settings in constructor parameters or fields. No generic map built from delegates.
6. The map handle is kept and disposed (BIS006/BIS007 report it otherwise).
7. A map instance is registered once at a time; registering it again before its handle is disposed (or from its own
   `Construct`) throws `MapAlreadyRegisteredException`. A map component pairs `Awake`/`OnDestroy` or
   `OnEnable`/`OnDisable`.

If anything fails, `Deconstruct` is called and nothing stays registered (several failures come as an
`AggregateException`).

## Pick the binding

| Binding | Creates | Allowed lifetimes |
|---|---|---|
| `Bind<T>()` | `new T()`, needs a public parameterless constructor | all |
| `Bind(() => new T(...))` | what the factory returns, called when an instance is needed | all |
| `Bind(instance)` | nothing, it binds the instance you pass | `AsSingleton()` only, required |

`MonoBehaviour`s, `ScriptableObject`s and other Unity objects can't be created with `new`: bind the existing object
with `Bind(instance).AsSingleton()`.

**The container never sets `[Inject]` fields of what it creates.** Give a created object its dependencies through the
factory, let it inject itself, or bind an object you injected yourself:

```csharp
// The factory passes them in. A map component can be injected from a parent layer first.
container.Bind(() => new Enemy(_sounds, score)).AsPooled(8, 8);

// The object injects itself and releases the injection when disposed.
public sealed class Hud : IDisposable
{
    [Inject] private readonly ScoreService _score;
    private readonly IInjectedObjectHandle _injection;
    public Hud(IInjectionLayerHandle layer) => _injection = Injector.Inject(this, layer);
    public void Dispose() => _injection.Dispose();
}
container.Bind(() => new Hud(layer)).AsSingleton();
```

## Pick the lifetime

| Lifetime | Instances | Disposed (`IDisposable`) by |
|---|---|---|
| `AsSingleton()` | one per binding, created on first use | the binding, when the map is removed |
| `AsTransient()` | a new one per resolve or injected field | its handle, when the handle or injection is released |
| `AsCached()` | one per layer that resolves it | the binding, when that layer or the map is removed |
| `AsPooled(maxPoolSize, poolWarmup)` | rented from a pool, new when empty | returned on release; disposed when the pool is full or the map is removed |
| `Bind(instance).AsSingleton()` | the instance you passed | never |

- `.NonLazy()` after `AsSingleton()` or `AsPooled(...)` creates the singleton, or warms up the pool, during
  registration instead of on first use.
- Shared state for a scope (score, save system, audio): `AsSingleton()` on the layer whose life matches it.
- One per scene or level from one root binding: `AsCached()` ("cached" is per *requesting* layer).
- Often created and destroyed (projectiles, enemies): `AsPooled(...)`, rented with `ResolveHandle` and returned by
  disposing the handle. `maxPoolSize` caps idle instances, not how many can be rented.

## Aliases

| Call | Resolvable as |
|---|---|
| `Bind<Foo>()` | `Foo` only |
| `.As<IFoo>()`, up to four type arguments, or `.As(params Type[])` | `Foo` and the listed types |
| `.AsAll()` | `Foo` and every base class and interface, except `object` and .NET SDK interfaces (`IDisposable`, `IEnumerable<T>`...) |
| `.AsAll().Except<IFoo>()` | as `AsAll()` without the excluded types |

An alias must be a base class or interface of the bound type (BIS001/BIS002, `InvalidArgumentTypeException`).
`As<object>()` throws. All aliases share one binding, so a singleton is the same instance under every alias. A .NET SDK
interface is only an alias when added explicitly: `.As<IDisposable>().AsAll()`. When two bindings on one layer claim the
same type, the last registered wins and the registration logs a warning listing the types (aliases from the .NET SDK
or Unity that both only share through aliases are left out): make it explicit with `Except<T>()`, `As<T>()` or a child
layer instead. A second instance of the same map type on one layer logs a warning too.

## A map component (Unity)

```csharp
[DefaultExecutionOrder(-2000)]   // register before anything injects from this layer
public sealed class AppMap : MonoBehaviour, IInjectionMap
{
    [SerializeField] private GameSettings _settings;
    private IInjectionMapHandle _mapHandle;

    private void Awake() => _mapHandle = Injector.RegisterMap(this, InjectionLayerManager.GetRootLayer());

    public void Construct(DiContainer container)
    {
        container.Bind(_settings).AsSingleton();
        container.Bind<SoundEffects>().AsSingleton().NonLazy();
    }

    public void Deconstruct() { }

    private void OnDestroy() => _mapHandle.Dispose();
}
```

## Compose maps

- A map may register other maps from `Construct` (`Injector.RegisterMap<BaseMap>(layer)`), keeping their handles to
  dispose in `Deconstruct`.
- A derived map can call the base `Construct` and `UnBind<T>()` a binding it replaces, then bind its own.
- To override a binding for part of the application, register a map with the replacement on a child layer rather than
  replacing the parent's map (see the `bis-layers-and-scenes` skill).

## More

- [Maps and bindings](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/03-Maps-And-Bindings.md),
  [Lifetimes and ownership](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/04-Lifetimes-And-Ownership.md),
  [Common mistakes](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/10-Common-Mistakes.md)
- Samples: 01 Hello Injection, 02 Alias Injection, 04 Factory Usage, 05 Lifetimes, 06 Pooling, 11 Scene References,
  12 Composing Maps.
