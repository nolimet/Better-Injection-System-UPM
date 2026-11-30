# 09 Scene Layer

A `MonoBehaviour` installer that creates a named layer for its scene, and removes it again when the scene unloads.

**Use it when** services should live exactly as long as a scene: a fresh score, level state or UI controller every
time the scene is loaded.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **SceneInstaller** component. Use one per scene.
3. Add a few more GameObjects with the **Coin** component, and give them different **Points** in the inspector.
4. Press Play. To see the layer being reset, put the same setup in a second scene and load it.

## Expected output

One line per coin, with the score adding up, for example:

```
Coin collected, score is now 10
Coin (1) collected, score is now 35
```

After loading the scene again the score starts from 0.

## Walkthrough

- **`SceneInstaller`** is both a `MonoBehaviour` and an `IInjectionMap`. `Injector.RegisterMap(this, layer)` registers
  the existing instance, so the map can use its own serialized fields in `Construct`.
- In `Awake` it creates a layer named `"Scene"` with `AddLayer(root, LayerName)` and binds a `ScoreService` singleton on
  it.
- `[DefaultExecutionOrder(-1000)]` makes the installer run before the other scripts, so the layer exists before anyone
  looks for it.
- **`Coin`** finds the layer by name with `InjectionLayerManager.GetLayer(SceneInstaller.LayerName)`, so it needs no
  reference to the installer.
- When the scene unloads, `OnDestroy` disposes the map and the layer. The next scene creates a fresh layer, and so a
  fresh `ScoreService`.

## Files

- `SceneInstaller.cs`: creates the scene layer and binds the score.
- `ScoreService.cs`: the per-scene service.
- `Coin.cs`: injected from the named layer.
