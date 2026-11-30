# 13 All Or Nothing

A failed injection leaves every field untouched and reports all missing bindings at once. A failed resolve throws
instead of returning `null`.

**Use it when** you want to understand what happens when a binding is missing, and why it surfaces immediately.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **AllOrNothing** component.
3. Press Play.

## Expected output

```
<InjectionFailedException message naming PartiallyBound, the layer and _notBound>
Bound field is set: False, not bound field is set: False
Missing binding: _first of type IInjectableInterface
Missing binding: _second of type AliasInjectableObject
Resolve failed: <ResolveFailedException message>
```

## Walkthrough

- **`PartialMap`** binds only `MyInjectableObject`, so every other type the targets ask for is missing.
- **`PartiallyBound`** has one bound and one unbound field. Every field is checked before anything is resolved or
  set, so the injection fails with an `InjectionFailedException` and **neither** field is set, not even the one that
  could have been. No instances are created either.
- **`NothingBound`** has two unbound fields. Both are reported in one exception, one entry in `InnerExceptions` per
  field, so you can fix them all at once.
- **`ResolveHandle<IInjectableInterface>`** for an unbound type throws a `ResolveFailedException` right away.
- The `using var handle` inside each `try` would release the handle if the call had succeeded.

## Files

- `AllOrNothing.cs`: the map, the targets and the three failing calls.
- The injectable types come from `00_Shared`.
