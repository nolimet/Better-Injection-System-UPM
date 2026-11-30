# 01 Hello Injection

The smallest complete use of the injector: a map that binds one type, and a `MonoBehaviour` that gets it injected.

**Use it when** you're new to BetterInjectionSystem and want to see the three moving parts (map, target, handles) in one
place.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **MyFirstTarget** component.
3. Press Play.

## Expected output

```
Default
Other Default
```

The two values of the injected `MyInjectableObject`, created with its parameterless constructor.

## Walkthrough

- **`MyFirstMap`** implements `IInjectionMap`. `Construct` describes the bindings:
  `container.Bind<MyInjectableObject>().AsSingleton()` means "create one `MyInjectableObject` and give every target the
  same instance". `Deconstruct` is called when the map is removed; there's nothing to clean up here.
- **`MyFirstTarget`** marks its dependency with `[Inject] private readonly MyInjectableObject _injectObject`. The
  injector can set `readonly` fields, and making them `readonly` stops anything else from writing them (analyzer rule
  BIS012).
- In `Start` the map is registered on the root layer, then `Injector.Inject(this, ...)` fills every `[Inject]` field.
  From that line on `_injectObject` is usable.
- Both calls return a **handle**. `OnDestroy` disposes them in reverse order: the injection handle clears the field
  again, the map handle removes the binding. Keeping and disposing handles is how everything is cleaned up.

## Files

- `MyFirstMap.cs`: the map.
- `MyFirstTarget.cs`: the injected `MonoBehaviour`.
- `MyInjectableObject` comes from `00_Shared`.
