# 02 Alias Injection

One bound instance injected under three different types: its own class, its base class and its interface.

**Use it when** consumers should depend on an interface or base class, while the map decides which concrete type
provides it.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **AliasInjectionTarget** component.
3. Press Play.

## Expected output

```
These are all the same instance! _injectedInterface, _injectedAliasObject, _injectedMyObject
_injectedInterface is the same as _injectedAliasObject: True
_injectedInterface is the same as _injectedMyObject: True
_injectedAliasObject is the same as _injectedMyObject: True
```

## Walkthrough

- `AliasInjectableObject` derives from `MyInjectableObject` and implements `IInjectableInterface`.
- **`AliasInjectionMap`** binds it with `.AsAll()`, which registers the binding under every base class and interface of
  the type at once. The bound type itself is always resolvable as well.
- **`AliasInjectionTarget`** asks for all three types. Because it's a single singleton binding, every field gets the
  exact same object, which the `==` checks confirm.
- To register only specific types, use `As<IInjectableInterface>()` instead of `AsAll()`. A type outside the
  hierarchy is rejected, at compile time by analyzer rule BIS001 and at runtime by `As` itself.

## Files

- `AliasInjectionMap.cs`: binds the object with `AsAll()`.
- `AliasInjectionTarget.cs`: injects it as three types.
- `AliasInjectableObject`, `MyInjectableObject` and `IInjectableInterface` come from `00_Shared`.
