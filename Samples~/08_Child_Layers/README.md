# 08 Child Layers

A child layer overrides one binding of its parent and still shares the parent's other bindings.

**Use it when** part of the application needs a different implementation of a service (a test double, a special mode,
one level that behaves differently) without changing everything else.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **ChildLayerUsage** component.
3. Press Play.

## Expected output

```
Good day, Alice. (greeting 1)
Hey Bob! (greeting 2)
```

## Walkthrough

- `Start` builds two layers: a parent layer under the root, and a child layer under the parent.
- **`ParentGreeterMap`** binds `FormalGreeter` as `IGreeter`, and a `GreetingCounter`, on the parent layer.
- **`ChildGreeterMap`** binds `CasualGreeter` as `IGreeter` on the child layer. A binding for the same type in a child
  layer takes precedence, for that layer and its own children only.
- `Greeting` is a plain class, not a `MonoBehaviour`: any class with `[Inject]` fields can be injected. One is injected
  from each layer:
    - the parent's gets the formal greeter,
    - the child's gets the casual greeter, but the **same** `GreetingCounter`, inherited from the parent. That's why the
      second greeting counts as number 2.
- `OnDestroy` releases the injections and maps, then disposes the parent layer, which disposes the child layer too.

## Files

- `GreeterMaps.cs`: the parent and child maps.
- `Greeters.cs`: the two greeters and the shared counter.
- `Greeting.cs`: the injected plain class.
- `ChildLayerUsage.cs`: builds the layers and runs both greetings.
