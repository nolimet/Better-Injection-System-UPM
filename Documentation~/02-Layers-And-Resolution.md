# Layers and resolution

## How a type is looked up

Each layer keeps a resolution table: requested type → (map, binding). It's built from the layer's own maps and all its
parents' maps, parents first, so a child's binding overwrites its parent's entry for the same type. Resolving is a
single lookup in the table of the layer you pass in, so the layer you pass decides what you get:

```
root:  IAudio → LoudAudio,  IScore → Score
└── menu (child): IAudio → MutedAudio

Resolve IAudio from root  → LoudAudio
Resolve IAudio from menu  → MutedAudio   (child override)
Resolve IScore from menu  → Score        (inherited from root)
```

A parent never sees its children's bindings. Resolving `IAudio` from `root` above never returns `MutedAudio`.

The table is rebuilt whenever a map is registered or removed on the layer or one of its ancestors. So a map registered
on the root later still reaches every existing child, and removing a child's override makes the parent's binding
visible again. Each layer's maps are replayed in registration order, so when two maps on the *same* layer bind one type,
the one registered last wins, also after a rebuild, and a warning says so (see
[Maps and bindings](03-Maps-And-Bindings.md#two-bindings-for-one-type-on-one-layer)).

The lookup order when nothing in the table matches:

1. The layer's table (its own bindings, then its parents').
2. The [fallback resolver](08-Fallback-Resolver.md), if one is registered.
3. Otherwise the resolve fails: `ResolveFailedException` for `ResolveHandle`, `InjectionFailedException` for
   `Inject`. A deferred injection waits instead.

`Injector.LayerContainsType<T>(layer)` checks only step 1.

## Types are matched exactly

The table is keyed by the exact requested type. A field of type `IAudio` only resolves if some binding is registered
*as* `IAudio`, through `As<IAudio>()` or `AsAll()`. A binding for a class that implements `IAudio` isn't enough on its
own. There's also no generic, array or collection resolution. A field of type `List<IAudio>` or `IAudio[]` needs a
binding for exactly that type.

## The root layer

- `GetRootLayer()` creates the root on first use and returns a new handle to it every time. All those handles point to
  the same layer.
- **Never dispose a root layer handle**, it throws an `InvalidOperationException`. To reset everything (in tests, or
  when restarting the application) call `InjectionLayerManager.ClearRootLayer()`. That disposes every layer, map,
  injection and resolved handle, and unregisters the fallback resolver.

## Child layers

- `InjectionLayerManager.AddLayer(parent, name)` creates a child. The name is optional.
- Named layers can be found later with `GetLayer(name)` (returns `null` when missing) or `TryGetLayer(name, out layer)`.
  Names are unique: adding a second layer with a name that's already in use throws.
- A layer can have any number of children, so independent parts of the application each get their own branch.
- Disposing a layer disposes its children first, then its maps, injections and pending deferred injections, and drops
  the instances cached for it (`AsCached()`).

## Which layer to inject from

Pick the shortest-lived layer that has everything the object needs, usually the layer of the scene or level the object
belongs to. When that layer is disposed, the object's injection is released with it. Injecting a level object from the
root would keep it attached to application-wide state after the level is gone.

Next: [Maps and bindings](03-Maps-And-Bindings.md).
