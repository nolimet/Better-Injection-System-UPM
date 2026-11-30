# 04 Factory Usage

A factory binding: the map provides a method that creates the instance, combined with the transient lifetime so every
resolve creates a new one.

**Use it when** an instance needs constructor arguments, configuration or setup that a parameterless constructor can't
do, or when every consumer needs its own instance.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **FactoryUsage** component.
3. Press Play.

## Expected output

A new line every frame, counting up:

```
1
2
3
...
```

## Walkthrough

- **`FactoryInjectionMap`** binds `container.Bind(FactoryMethod).AsTransient()`. `Bind(Func<T>)` calls the method every
  time an instance is needed, instead of `new T()`.
- The factory is an instance method of the map, so it can use the map's own state: here a counter that numbers each
  instance it creates.
- `AsTransient()` creates a new instance on every resolve. `Update` resolves one per frame, so the counter goes up
  every frame.
- The handle is released at the end of `Update` with `using var`. A transient is disposed (if it is `IDisposable`) when
  its handle is released; sample 07 shows that in action.

## Files

- `FactoryInjectionMap.cs`: the map with the factory method.
- `FactoryUsage.cs`: resolves a new instance every frame.
- `MyInjectableObject` comes from `00_Shared`.
