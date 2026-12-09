# 10 Layer Teardown

Disposing a layer unwinds everything that was registered, resolved and injected through it, with one call.

**Use it when** you want to end a section of the application (a level, a menu, a session) and be sure nothing it set
up stays behind.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **LayerTeardown** component.
3. Press Play.

## Expected output

```
Before: field is set: True, layer can be found: True
After: field is set: False, layer can be found: False
Layer handle extinguished: True
Map handle extinguished: True
Resolve handle extinguished: True
```

## Walkthrough

- `Start` creates a layer named `"Level"`, registers `LevelMap` on it (a singleton `MyInjectableObject`), resolves a
  value from it, and injects the component
  itself from it.
- **`layer.Dispose()`** tears it all down: the map is removed, the resolve handle is released, the `[Inject]` field is
  set back to `null`, and the name can no longer be found.
- Every handle that depended on the layer is now **extinguished** (`IsExtinguished` is true). Using an extinguished
  handle throws an `ExtinguishedHandleException`, but disposing one again is harmless. That's why the `using var`
  handles can still be disposed at the end of `Start`, and `OnDestroy` can still dispose the injection handle.

## Files

- `LevelMap.cs`: the map registered on the layer.
- `LayerTeardown.cs`: sets up a layer and tears it down.
- `MyInjectableObject` comes from `00_Shared`.
