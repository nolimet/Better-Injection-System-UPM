---
name: bis-layers-and-scenes
description: Structures Better Injection System layers (root, child and named layers) for an application, its scenes and levels, overrides bindings in a child layer, and tears layers down. Use when setting up injection for a new scene or level, deciding which layer a map or object belongs on, replacing a service for part of the game, or resetting the container (tests, domain reload) in a Unity project that uses com.nolimet.betterinjectionsystem.
metadata:
  package-version: "0.3.3"
---

# Layers and scenes

A layer is a scope. It resolves its own bindings and those of all its parents; a child's binding for a type overrides
its parent's. A parent never sees its children's bindings. Disposing a layer removes everything registered, resolved
and injected through it, including its child layers.

## The calls

```csharp
IInjectionLayerHandle root  = InjectionLayerManager.GetRootLayer();          // created on first use
IInjectionLayerHandle level = InjectionLayerManager.AddLayer(root, "Level");  // child, name optional
IInjectionLayerHandle again = InjectionLayerManager.GetLayer("Level");        // null when there is none
bool exists = InjectionLayerManager.TryGetLayer("Level", out var found);
level.Dispose();                                                              // children, maps, injections, cached instances
InjectionLayerManager.ClearRootLayer();                                       // everything, and the fallback resolver
```

- **Never dispose a root layer handle**: it throws `InvalidOperationException`. Use `ClearRootLayer()`.
- Layer names are unique: adding a second layer with a name in use throws. Two scenes loaded additively need different
  names.
- `GetLayer`/`TryGetLayer` return a handle to the existing layer; dispose only the handle that `AddLayer` returned,
  owned by whoever created the layer.

## Design the tree

Map each layer to something with a lifetime:

```
root                      application: settings, save system, audio  (AppMap, lives for the whole run)
├── MainMenu              menu scene: menu services                  (created and disposed by the scene's map)
└── Game                  gameplay scene
    └── Level             one level: score, spawner, pooled enemies  (disposed when the level ends)
```

- Put a service on the layer whose life matches the service. Per-level state on the root outlives the level.
- Inject an object from the shortest-lived layer that has everything it needs, usually its scene or level layer.
  Injecting a level object from the root fails (the root doesn't see level bindings) or silently takes the root's
  binding instead of the level's override.
- A field is supplied by the nearest layer, going up, that binds its type. Removing the child's maps doesn't touch
  fields supplied by the root's maps.

## A scene layer in Unity

```csharp
[DefaultExecutionOrder(-1000)]
public sealed class SceneMap : MonoBehaviour, IInjectionMap
{
    [SerializeField] private string _layerName = "Game";
    [SerializeField] private LevelSettings _settings;
    private IInjectionLayerHandle _layer;
    private IInjectionMapHandle _mapHandle;

    private void Awake()
    {
        _layer = InjectionLayerManager.AddLayer(InjectionLayerManager.GetRootLayer(), _layerName);
        _mapHandle = Injector.RegisterMap(this, _layer);
    }

    public void Construct(DiContainer container) => container.Bind(_settings).AsSingleton();
    public void Deconstruct() { }

    private void OnDestroy()
    {
        _mapHandle.Dispose();
        _layer.Dispose();   // releases everything injected from the scene layer
    }
}
```

Objects in the scene inject from `InjectionLayerManager.GetLayer("Game")`. Give the scene map an earlier
`[DefaultExecutionOrder]` than those objects, or have them use `Injector.DeferInjection`.

## Override a binding for part of the game

Register a map with the replacement on a child layer. Everything resolved from that child (and its children) gets the
override; everything else keeps the parent's binding:

```csharp
// root: container.Bind<LoudAudio>().As<IAudio>().AsSingleton();
// menu: container.Bind<MutedAudio>().As<IAudio>().AsSingleton();
// resolve IAudio from menu -> MutedAudio, from root -> LoudAudio
```

Resolution tables are rebuilt whenever a map is registered or removed on a layer or an ancestor, so a map registered on
the root later still reaches existing children, and removing the child's override makes the parent's binding visible
again.

## Teardown order and what goes away

Disposing a layer disposes its child layers first, then its maps (bindings disposed in reverse order of binding, then
their handles and injected fields released), its pending deferred injections and the instances cached for it
(`AsCached()`). Handles held elsewhere become extinguished; disposing them again does nothing, so `OnDestroy` order
doesn't matter.

## Resetting

- **Tests**: call `InjectionLayerManager.ClearRootLayer()` in teardown; the container is static and shared.
- **Domain reload disabled** (Enter Play Mode Options): the container survives between play sessions. Call
  `ClearRootLayer()` at startup or on quit.

## More

- [Layers and resolution](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/02-Layers-And-Resolution.md),
  [Handles and teardown](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/07-Handles-And-Teardown.md),
  [Unity patterns](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/09-Unity-Patterns.md)
- Samples: 05 Lifetimes, 08 Child Layers, 09 Scene Layer, 10 Layer Teardown, 15 Putting It Together.
- **Window > Better Injection System > Inspector**, *Layers* tab: the tree, each layer's maps, overrides and what it
  resolves.
