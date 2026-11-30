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
| installer | a class implementing `IInjectionMap`, registered with `Injector.RegisterMap` |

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

### Injecting before the installer ran

In Unity, a component's `Awake` can run before the installer's `Awake`. Give installers an early
`[DefaultExecutionOrder]`, or use `Injector.DeferInjection`.

### Using an instance after releasing its handle

A pooled instance goes back to the pool when its handle is released and may be handed to someone else. A transient is
disposed. Don't keep references to them past the handle.

### Expecting a later binding to replace a fallback type

Once a type has been resolved through the [fallback resolver](08-Fallback-Resolver.md), it keeps coming from there,
even after a map binds it. A warning says so. It switches over when the fallback stops resolving the type or is
unregistered.
