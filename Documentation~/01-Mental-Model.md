# Mental model

Five concepts, from outside in.

```
Injector / InjectionLayerManager   static entry points, one container per process
└── Layer (root)                   a scope, owns the resolution table
    ├── Map                        a group of bindings, registered and removed together
    │   └── Binding                "type X comes from here, with this lifetime"
    └── Layer (child)              sees its own bindings and every parent's, its own win
        └── ...
Handles                            returned by every call, disposing one undoes that call
```

## The container

There is one `DiContainer` per process, behind the static `Injector` and `InjectionLayerManager` classes. You never
create it, pass it around or resolve from it directly. Every registration, resolve and injection takes the same lock,
so the system is thread safe, but calls are serialized.

## Layers

A layer is a scope. The root layer exists for the whole application (`InjectionLayerManager.GetRootLayer()`). Child
layers (`AddLayer(parent, name)`) usually map to something with a shorter life: a scene, a level, a menu. A layer
resolves its own bindings and those of all its parents, and a child's binding for a type overrides its parent's.
Disposing a layer removes everything registered or injected through it, including its child layers.

## Maps

A map (`IInjectionMap`) is a group of bindings registered on one layer. `Construct(container)` binds types,
`Deconstruct()` is called when the map is removed. A map is registered completely or not at all: if `Construct` throws
or a binding is invalid, `Deconstruct` is called and the registration throws. Removing a map (disposing its handle)
removes all its bindings at once.

## Bindings

A binding says where instances of a type come from (`new T()`, a factory, or one existing instance) and how long they
live (the lifetime). Aliases (`As<TInterface>()`, `AsAll()`) make the same binding resolvable under other types.

## Handles

Every operation returns a handle. Disposing it undoes the operation:

| Call | Handle | Disposing it |
|---|---|---|
| `Injector.RegisterMap` | `IInjectionMapHandle` | removes the map and everything resolved or injected from its bindings |
| `Injector.Inject` / `DeferInjection` | `IInjectedObjectHandle` | clears the fields and releases their instances (or cancels a pending injection) |
| `Injector.ResolveHandle<T>` | `IInjectionInstanceHandle<T>` | releases the instance (disposes a transient, returns a pooled one) |
| `InjectionLayerManager.AddLayer` | `IInjectionLayerHandle` | disposes the layer, its children, maps and injections |
| `Injector.RegisterFallbackResolver` | `IFallbackResolverHandle` | unregisters it and releases everything resolved through it |

Using a handle after it was disposed (`IsExtinguished == true`) throws an `ExtinguishedHandleException`. Disposing it
again does nothing.

## How a typical application uses it

```csharp
// At startup: application-wide services on the root layer
var root = InjectionLayerManager.GetRootLayer();
var appMap = Injector.RegisterMap<AppMap>(root);

// Per level: a child layer with its own map
var level = InjectionLayerManager.AddLayer(root, "Level");
var levelMap = Injector.RegisterMap<LevelMap>(level);

// Objects get their dependencies from the layer they belong to
var hud = new Hud();
var hudInjection = Injector.Inject(hud, level);

// Leaving the level: one dispose releases the level map, the HUD's injection and everything resolved from the level
level.Dispose();
```

Next: [Layers and resolution](02-Layers-And-Resolution.md).
