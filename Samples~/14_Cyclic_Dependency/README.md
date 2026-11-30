# 14 Cyclic Dependency

A target whose `[Inject]` fields lead back to itself is rejected with a `CyclicDependencyException`, before anything
is injected.

**Use it when** you want to see how the injector reacts to a dependency cycle.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **CyclicDependency** component.
3. Press Play.

## Expected output

```
Injection rejected: <CyclicDependencyException message describing the Chicken -> Egg -> Chicken cycle>
```

## Walkthrough

- `Chicken` injects an `Egg`, and `Egg` injects a `Chicken`. Both are bound, so no binding is missing.
- `Injector.Inject(new Chicken(), root)` checks the `[Inject]` fields of the target and of the types they lead to. It
  finds the way back to `Chicken` and throws a `CyclicDependencyException`. Nothing is created or injected.
- The check is done once per type and cached, so later injections of the same type don't pay for it again.
- To fix a real cycle, move the shared part into a third type that both depend on, or resolve one side later with
  `ResolveHandle` instead of an `[Inject]` field.

## Files

- `CyclicDependency.cs`: the two types, their map and the component that tries to inject them.
