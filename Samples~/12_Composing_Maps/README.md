# 12 Composing Maps

Three ways to build bigger maps out of smaller ones: `AsAll().Except<T>()`, `UnBind<T>()` in a derived map, and a map
that registers another map.

**Use it when** maps start repeating each other, or a scene should register one map that brings everything it needs.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **ComposingMapsUsage** component.
3. Press Play. Then stop, tick **Muted** in the inspector and play again.

## Expected output

Not muted:

```
IAudioPlayer can be resolved: True
IVolumeControl can be resolved: False
AudioPlayer can be resolved: True
InputReader can be resolved: True
Playing theme.ogg at volume 1
```

Muted:

```
IAudioPlayer can be resolved: True
IVolumeControl can be resolved: False
AudioPlayer can be resolved: False
InputReader can be resolved: True
Muted, skipped theme.ogg
```

## Walkthrough

- **`AsAll().Except<T>()`**: `AudioMap` registers `AudioPlayer` under all its interfaces, then leaves `IVolumeControl`
  out again, so nobody can resolve the volume control. Analyzer rule BIS002 reports `Except` with a type that isn't in
  the hierarchy.
- **`UnBind<T>()`**: `MutedAudioMap` derives from `AudioMap`, calls `base.Construct` and then removes the `AudioPlayer`
  binding again, replacing it with `MutedAudioPlayer` as `IAudioPlayer`. That's why `AudioPlayer` can't be resolved when
  muted.
- **Nested maps**: `GameMap` registers `AudioMap` or `MutedAudioMap` from its own `Construct`, and binds `InputReader`
  itself. It keeps the nested map's handle and disposes it in `Deconstruct`, so the nested map is removed together with
  it. `Deconstruct` is also called when `Construct` fails, so a nested map never stays behind.
- `GameMap` takes constructor arguments, so it's registered as an instance:
  `RegisterMap(new GameMap(root, _muted), root)`.
- `Injector.LayerContainsType<T>(layer)` checks whether a type can be resolved without resolving it.

## Files

- `ComposedMaps.cs`: `AudioMap`, `MutedAudioMap` and `GameMap`.
- `AudioPlayers.cs`: the audio types and `InputReader`.
- `ComposingMapsUsage.cs`: registers `GameMap` and checks what can be resolved.
