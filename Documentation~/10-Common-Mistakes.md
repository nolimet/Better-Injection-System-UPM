# Common mistakes

Code that looks right, particularly to anyone (or any model) that knows other DI containers, but isn't.

### Expecting the container to inject bound types

```csharp
public class ScoreService { [Inject] private readonly SaveSystem _save; }
container.Bind<ScoreService>().AsSingleton();   // _save stays null: the container never injects what it creates
```

Pass dependencies through a factory, `Bind(() => new ScoreService(save))`, or inject the instance yourself. See
[Maps and bindings](03-Maps-And-Bindings.md#the-container-doesnt-inject-what-it-creates).

### Constructor or property injection

```csharp
public ScoreService(SaveSystem save) { ... }   // not called by Bind<ScoreService>(), which needs new()
[Inject] public SaveSystem Save { get; set; }  // properties are never injected
```

Only fields are injected. Constructors with parameters only work through a factory binding.

### APIs from other containers

`Container.Resolve<T>()`, `[Inject] void Construct(...)`, `Bind<IFoo>().To<Foo>()`, `FromInstance`, `AsSingle`,
`IServiceCollection`, `Lifetime.Scoped`: none of these exist. The equivalents:

| Elsewhere | Here |
|---|---|
| `Bind<IFoo>().To<Foo>().AsSingle()` | `container.Bind<Foo>().As<IFoo>().AsSingleton()` |
| `Bind<Foo>().FromInstance(foo)` | `container.Bind(foo).AsSingleton()` |
| `container.Resolve<Foo>()` | `using var h = Injector.ResolveHandle<Foo>(layer); h.GetInstance()` |
| `container.Inject(obj)` | `var handle = Injector.Inject(obj, layer)`, and dispose it later |
| sub-container / scope | `InjectionLayerManager.AddLayer(parent, name)` |
| installer (registers bindings once) | a map: a class implementing `IInjectionMap`, registered with `Injector.RegisterMap` |

### Maps built from delegates ("action maps")

```csharp
// Don't: one generic map type that runs whatever construct and deconstruct actions it is given
public sealed class ActionMap : IInjectionMap
{
    private readonly Action<DiContainer> _construct;
    private readonly Action _deconstruct;

    public ActionMap(Action<DiContainer> construct, Action deconstruct) => (_construct, _deconstruct) = (construct, deconstruct);

    public void Construct(DiContainer container) => _construct(container);
    public void Deconstruct() => _deconstruct();
}

GameObject root = null;
var map = Injector.RegisterMap(new ActionMap(
    container => { root = new GameObject("World"); container.Bind<ScoreService>().AsSingleton(); },
    () => Object.Destroy(root)), layer);
```

Outside unit tests this is bad practice, don't write them. In a test, a delegate map is a fine way to set up a few
bindings inline. In application code a map is the unit you register, remove, compose and inspect, and a delegate map
throws away everything that makes it one:

- **Every map is the same type.** The [Inspector window](09-Unity-Patterns.md#the-package), `RegisterMap<T>()` and
  error messages identify a map by its type, so they all say `ActionMap` and nothing tells you which bindings came from
  where.
- **The bindings and the state hide in closures.** What a layer binds can no longer be read from one class, and the
  state the map needs (the GameObject created in one lambda and destroyed in the other) is shared between two delegates
  through a captured variable instead of living in a field.
- **It can't be composed.** Nothing can derive from it, so a derived map that calls the base `Construct` and
  `UnBind<T>()`s what it replaces ([Maps and bindings](03-Maps-And-Bindings.md#a-map)) is impossible.
- **`Deconstruct` becomes an optional argument.** The cleanup that belongs next to `Construct` is easy to leave out.

Write one class per map. Settings come in through its constructor (or serialized fields, for a map component), and
the state of one registration lives in its fields:

```csharp
public sealed class WorldMap : IInjectionMap
{
    private readonly WorldSettings _settings;
    private GameObject _root;

    public WorldMap(WorldSettings settings) => _settings = settings;

    public void Construct(DiContainer container)
    {
        _root = new GameObject("World");
        container.Bind(_settings).AsSingleton();
        container.Bind<ScoreService>().AsSingleton();
    }

    public void Deconstruct() => Object.Destroy(_root);
}

var map = Injector.RegisterMap(new WorldMap(settings), layer);
```

A new instance per registration keeps one registration's state apart from another's, so the same map type can be
registered on several layers.

### Binding without a lifetime

```csharp
container.Bind<ScoreService>();             // InvalidBindingException when the map is registered
container.Bind(settings);                   // same, an instance binding needs AsSingleton() too
container.Bind<ScoreService>().AsSingleton(); // OK
```

### Resolving an interface that was never aliased

```csharp
container.Bind<FileSaveSystem>().AsSingleton();
[Inject] private readonly ISaveSystem _save;   // fails: only FileSaveSystem is resolvable
```

Add `.As<ISaveSystem>()` or `.AsAll()`.

### Expecting `AsAll()` to register .NET SDK interfaces

```csharp
container.Bind<Connection>().AsAll().AsSingleton();   // Connection : IConnection, IDisposable
[Inject] private readonly IDisposable _connection;      // fails: AsAll() skips IDisposable
```

`AsAll()` leaves out interfaces from the .NET SDK (`IDisposable`, `IEquatable<T>`, `IEnumerable<T>`...). Inject your
own interface (`IConnection`), or add the SDK one explicitly: `.As<IDisposable>().AsAll()`.

### Registering the same map instance twice

```csharp
var map = new WorldMap(settings);
_first = Injector.RegisterMap(map, root);
_second = Injector.RegisterMap(map, level);   // MapAlreadyRegisteredException: map is still registered
```

One instance would be constructed twice and deconstructed by both handles. Register a new instance per registration
(`new WorldMap(settings)` again), or dispose the first handle before registering it again. For a map component that
registers itself, register in `Awake` and dispose in `OnDestroy`; when you register in `OnEnable`, dispose in
`OnDisable`.

### Two maps binding the same type on one layer

```csharp
container.Bind<MusicPlayer>().AsAll().AsSingleton();    // in MusicMap,  MusicPlayer : IAudio
container.Bind<EffectsPlayer>().AsAll().AsSingleton();  // in EffectsMap, EffectsPlayer : IAudio, same layer
[Inject] private readonly IAudio _audio;                // whichever map was registered last, plus a warning
```

The warning lists the types bound twice. Leave the shared type out of one of them (`.AsAll().Except<IAudio>()`), list
only what you mean with `As<T>()`, or register the overriding map on a child layer when the override is intended.
Registering a second instance of the same map type on one layer does the same to every binding of the map, and logs its
own warning.

### Dropping handles

```csharp
Injector.Inject(this, layer);                                    // BIS008: can never be released
var score = Injector.ResolveHandle<Score>(layer).GetInstance();  // BIS004: transient leaks, pooled never returns
```

Keep handles and dispose them (`OnDestroy`, `using`).

### Disposing the root layer

```csharp
InjectionLayerManager.GetRootLayer().Dispose();   // InvalidOperationException
InjectionLayerManager.ClearRootLayer();           // resets the whole container
```

### Assigning `[Inject]` fields

```csharp
[Inject] private ScoreService _score = null!;   // BIS003: initializer; BIS012: not readonly
[Inject] private readonly ScoreService _score;  // OK, the analyzer suppresses the compiler warnings
```

### Injecting from the wrong layer

Resolving from a parent layer never sees bindings registered on a child. If a level object needs level services,
inject it from the level layer. Injecting it from the root fails, or silently gets the root's binding instead of the
level's override.

### Assuming the target's layer supplied the binding

An object injected on a child layer gets each field from the nearest layer, going up, that binds the field's type.
That may be the root, not the child. Releasing the child's maps then doesn't touch those fields, and releasing the
root's map clears them although the object lives on the child layer. The Inspector window's *Injections* tab shows
both, per field: *Registered on* (the layer of the map that supplied it) and *Requested from* (the target's layer).

### Injecting before the map is registered

In Unity, a component's `Awake` can run before the `Awake` of the map component it depends on. Give map components an early
`[DefaultExecutionOrder]`, or use `Injector.DeferInjection`.

### Using an instance after releasing its handle

A pooled instance goes back to the pool when its handle is released and may be handed to someone else. A transient is
disposed. Don't keep references to them past the handle.

### Leaving the old inject attribute on migrated classes

The fallback resolver's [legacy inject attributes](08-Fallback-Resolver.md#legacy-inject-attributes) only count
while it is registered. A class still marked with the old attribute loses its injection as soon as the fallback
resolver is unregistered: its fields stay `null`, or `Inject` throws an `InvalidInjectionTargetException` when it has
no `[Inject]` field.

```csharp
public class ScoreLogger
{
    [OldSystem.Inject] private readonly ScoreService _score;  // wrong: only injected while the fallback resolver is registered
    [Inject] private readonly ScoreService _score;            // right
}
```

The inspector's *Fallback resolver* tab lists the fields still to change. The console only gets one warning per
registration of the fallback resolver, so don't expect a warning per field: open the tab (the link in that warning).

### Silencing the warnings on legacy inject fields by hand

A field marked with a legacy inject attribute gets the compiler's "never assigned" warning (CS0649) unless the analyzer
knows the attribute. Don't hide it with `#pragma` or `= null!`; list the attribute in the
[analyzer option](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md#legacy-inject-attributes), with the same attributes as
`LegacyInjectAttributes`:

```csharp
#pragma warning disable CS0649                              // wrong: hides it for every field, also ones nothing injects
[OldSystem.Inject] private readonly ScoreService _score;
```

```ini
# wrong: short names, a dot before a nested type, or an .editorconfig in Unity are all silently ignored
bis.legacy_inject_attributes = Inject, OldSystem.Container.InjectAttribute

# right: full metadata names (`+` before a nested type), in a .globalconfig in Unity
is_global = true
bis.legacy_inject_attributes = OldSystem.InjectAttribute, OldSystem.Container+InjectAttribute
```

A name the compilation can't find is ignored without a warning, so if the warnings stay, check the name. And don't
list an attribute the registered fallback resolver doesn't list: the warnings go away, but nothing sets those fields.

### Expecting a later binding to replace a fallback type

Once a type has been resolved through the [fallback resolver](08-Fallback-Resolver.md), it keeps coming from there,
even after a map binds it. A warning says so. It switches over when the fallback stops resolving the type or is
unregistered.
