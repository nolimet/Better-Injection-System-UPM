# 03 Resolver

Resolving a single value with `Injector.ResolveHandle<T>()` instead of injecting fields.

**Use it when** you need a dependency once, in a method, or in code that can't have `[Inject]` fields, such as a static
helper or a short-lived calculation.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **ResolverUsage** component.
3. Press Play.

## Expected output

```
Default Interface Value
```

## Walkthrough

- **`ResolverMap`** binds `AliasInjectableObject` with `AsAll()`, so it can also be resolved as `IInjectableInterface`
  (sample 02 explains aliases). `Start` registers it on the root layer.
- `Injector.ResolveHandle<IInjectableInterface>(layer)` returns a handle; `GetInstance()` returns the value.
- The handle is declared with **`using var`**, so it's released at the end of `Start`. For a singleton that only
  unregisters the handle. For a transient it disposes the instance, and for a pooled binding it returns the instance to
  the pool (see samples 06 and 07). Always keep and dispose resolve handles; discarding one is reported by analyzer
  rule BIS004.
- Resolving a type that isn't bound throws a `ResolveFailedException` instead of returning `null` (see sample 13).

## Files

- `ResolverMap.cs`: the map.
- `ResolverUsage.cs`: registers the map and resolves the value.
- `AliasInjectableObject` and `IInjectableInterface` come from `00_Shared`.
