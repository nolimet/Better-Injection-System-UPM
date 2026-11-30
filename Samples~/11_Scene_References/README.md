# 11 Scene References

Binding objects that already exist (a scene `Camera` and a `ScriptableObject` asset) with `Bind(instance)`, assigned in
the inspector.

**Use it when** the dependency isn't something the injector should create: scene objects, assets, or anything that
Unity or another system already made.

## Setup

1. Create a config asset: **Assets > Create > BetterInjectionSystem Samples > Game Config**. Set its **Player Name** and
   **Move Speed**.
2. Create a scene with a **Main Camera**.
3. Add an empty GameObject with the **SceneReferenceInstaller** component, and assign the camera and the config asset.
4. Add a visible object (e.g. **3D Object > Sphere**) with the **PlayerMover** component.
5. Press Play.

## Expected output

```
Player moves at 5 in front of Main Camera
```

The sphere circles in front of the camera, faster or slower depending on the config's Move Speed.

## Walkthrough

- **`SceneReferenceInstaller`** is a `MonoBehaviour` map with serialized fields. In `Construct` it binds the assigned
  objects with `container.Bind(_camera)` and `container.Bind(_config)`.
- An existing instance is always a singleton: every target gets that exact object.
- `[DefaultExecutionOrder(-1000)]` registers the map before `PlayerMover.Start` asks for it.
- **`PlayerMover`** injects `Camera` and `GameConfig`, so it doesn't need `Camera.main` or its own reference to the
  asset. Swap the config asset in the installer and every injected object uses the new one.

## Files

- `GameConfig.cs`: the `ScriptableObject`.
- `SceneReferenceInstaller.cs`: binds the inspector references.
- `PlayerMover.cs`: uses the injected camera and config.
