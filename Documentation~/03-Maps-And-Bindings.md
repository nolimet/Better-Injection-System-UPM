# Maps and bindings

## A map

```csharp
public class GameMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<ScoreService>().AsSingleton();
        container.Bind<FileSaveSystem>().As<ISaveSystem>().AsSingleton();
        container.Bind(() => new Logger("Game")).AsTransient();
    }

    public void Deconstruct() { }
}

var mapHandle = Injector.RegisterMap<GameMap>(layer);    // or RegisterMap(new GameMap(...), layer)
```

- `Bind` and `UnBind` only work inside `Construct`. Calling them anywhere else throws an `InvalidOperationException`.
  Don't store the `DiContainer` to use later.
- Registering validates the map: it needs at least one binding, and every binding needs a lifetime. If anything fails,
  `Deconstruct` is called and nothing stays registered. Several failures are thrown together in an `AggregateException`.
- A map may register other maps from `Construct` (`Injector.RegisterMap(...)`), for example a base map plus extras.
- `UnBind<T>()` removes a binding added earlier in the same `Construct`, which is useful in a derived map that overrides
  `Construct` and calls the base first.
- Write one class per map, with its settings in its constructor or fields. Don't build maps from delegates (a generic
  map that takes construct and deconstruct actions) outside unit tests, see
  [Common mistakes](10-Common-Mistakes.md#maps-built-from-delegates-action-maps).
- A `MonoBehaviour` can be its own map (it implements `IInjectionMap` and registers `this`). That's the usual way to
  give a map inspector settings and scene references, see [Unity patterns](09-Unity-Patterns.md).

## The three ways to bind

| Binding | Creates | Lifetimes |
|---|---|---|
| `Bind<T>()` | `new T()`, `T` needs a public parameterless constructor | `AsSingleton`, `AsTransient`, `AsCached`, `AsPooled` |
| `Bind(() => new T(...))` | whatever the factory returns | `AsSingleton`, `AsTransient`, `AsCached`, `AsPooled` |
| `Bind(instance)` | nothing, the instance you pass | `AsSingleton` only (required) |

A binding without a lifetime fails the registration with an `InvalidBindingException`. `Bind<object>()` and
`Bind<object>(instance)` throw.

## The container doesn't inject what it creates

This is the most common misunderstanding. Unlike many containers, this one doesn't wire up object graphs.
`Bind<ScoreService>()` calls `new ScoreService()`, and if `ScoreService` has `[Inject]` fields, they stay `null`. There
is no constructor injection either.

There are three ways to give a bound object its dependencies:

```csharp
// 1. A factory that passes them in. The map itself is injected first, or creates them in Construct.
public class LevelMap : MonoBehaviour, IInjectionMap
{
    [Inject] private readonly SoundEffects _sounds;   // the map is injected from the parent layer first

    public void Construct(DiContainer container)
    {
        var score = new LevelScore();
        container.Bind(score).AsSingleton();
        container.Bind(() => new Enemy(_sounds, score)).AsPooled(8, 8);
    }

    public void Deconstruct() { }
}

// 2. The object injects itself, and releases its injection when it is disposed.
public sealed class Hud : IDisposable
{
    [Inject] private readonly ScoreService _score;
    private readonly IInjectedObjectHandle _injection;

    public Hud(IInjectionLayerHandle layer) => _injection = Injector.Inject(this, layer);

    public void Dispose() => _injection.Dispose();
}
// container.Bind(() => new Hud(layer)).AsSingleton();

// 3. Bind an instance that was already injected.
var hud = new Hud();
var hudInjection = Injector.Inject(hud, root);
// container.Bind(hud).AsSingleton();
```

A factory is called when an instance is needed: when a field is injected, or on the first `GetInstance()` of a
handle. It may call `Injector.Inject`.

## Aliases

By default a binding is only resolvable as its own type.

| Call | Resolvable as |
|---|---|
| `Bind<Foo>()` | `Foo` |
| `.As<IFoo>()`, `.As<IFoo, FooBase>()` (up to four), `.As(params Type[])` | `Foo` plus the listed types |
| `.AsAll()` | `Foo` plus every base class and interface except `object` |
| `.AsAll().Except<IDisposable>()` | as `AsAll()`, without the excluded types |

The aliases come before the lifetime: `Bind<Foo>().As<IFoo>().AsSingleton()`. An alias must be a base class or
interface of the bound type, otherwise it throws an `InvalidArgumentTypeException`, and the analyzer reports it while
you type (BIS001, BIS002). `As<object>()` throws. All aliases share the binding, so with `AsSingleton()`,
`Resolve<Foo>()` and `Resolve<IFoo>()` return the same instance.

If two bindings on the same layer claim the same type (for example two `AsAll()` bindings that share an interface),
the one registered last wins. Don't rely on this. Use `Except<T>()` or a child layer to make the choice explicit.

Next: [Lifetimes and ownership](04-Lifetimes-And-Ownership.md).
