# 05 Lifetimes

Singleton, transient and cached compared side by side, resolved from a layer and from its child layer.

**Use it when** you're choosing a lifetime for a binding and want to see the difference.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **LifetimeComparison** component.
3. Press Play.

## Expected output

```
SingletonObject: layer #1, layer again #1, child layer #1
TransientObject: layer #1, layer again #2, child layer #3
CachedObject: layer #1, layer again #1, child layer #2
```

## Walkthrough

- Every type counts its own instances, so the number shows whether a resolve created a new one.
- **`LifetimeMap`** binds one type per lifetime on a layer, and `LifetimeComparison` creates a child layer under it.
- `LogInstances<T>()` resolves each type twice from the layer and once from the child layer:
    - **`AsSingleton()`**: one instance everywhere: #1, #1, #1.
    - **`AsTransient()`**: a new instance on every resolve: #1, #2, #3.
    - **`AsCached()`**: one instance per layer it's resolved from. The layer reuses #1, the child layer gets its own #2.
- `OnDestroy` disposes the map, then the layer, which also disposes the child layer.
- The fourth lifetime, `AsPooled()`, is shown in sample 06.

## Files

- `LifetimeMap.cs`: one binding per lifetime.
- `LifetimeObjects.cs`: the counted types.
- `LifetimeComparison.cs`: creates the layers and logs the instances.
