---
name: bis-troubleshooting
description: Diagnoses and fixes Better Injection System errors - its exceptions (InjectionFailedException, ResolveFailedException, InvalidBindingException, CyclicDependencyException, AlreadyInjectedException, MapAlreadyRegisteredException, ExtinguishedHandleException and others), its analyzer diagnostics BIS001-BIS014, and [Inject] fields that stay null. Use when injection code throws, a BIS diagnostic appears, or a dependency is missing or wrong at runtime in a project that uses com.nolimet.betterinjectionsystem.
metadata:
  package-version: "0.3.3"
---

# Troubleshooting

Fix the cause, not the symptom: never silence a BIS diagnostic, catch an injection exception to carry on, or add
`= null!`/`#pragma` to an `[Inject]` field. Each exception is thrown before anything is changed, so the message names
what to fix.

## Exceptions

| Exception | Cause | Fix |
|---|---|---|
| `InjectionFailedException` | One or more `[Inject]` fields have no binding on the layer or its parents. `InnerExceptions` holds a `ResolveFailedException` per field. Nothing was set. | Bind the type, alias the binding (`As<IFoo>()`), inject from the layer that has the binding, or register the map before injecting (`[DefaultExecutionOrder]`, `DeferInjection`). |
| `ResolveFailedException` | `ResolveHandle<T>` found no binding for `T`. | As above. |
| `InvalidBindingException` | A binding has no lifetime. Thrown by `RegisterMap`; `Deconstruct` was called and nothing stayed registered. | End every binding with `AsSingleton()`, `AsTransient()`, `AsCached()` or `AsPooled(...)`; `Bind(instance)` takes `AsSingleton()`. |
| `InvalidOperationException` from `RegisterMap` | The map bound nothing in `Construct`. | Bind at least one type, or don't register the map. |
| `AggregateException` from `RegisterMap` | Several bindings failed, or `Construct` and `Deconstruct` both threw. | Fix each inner exception. |
| `InvalidOperationException` from `Bind`/`UnBind` | Called outside `IInjectionMap.Construct`, on a stored container. | Bind only inside `Construct`. |
| `InvalidOperationException` from disposing a layer | The root layer handle was disposed. | Use `InjectionLayerManager.ClearRootLayer()`. |
| `InvalidOperationException` from `RegisterFallbackResolver` | A fallback resolver is already registered. | Dispose the first one's handle. |
| `InvalidArgumentTypeException` | `As<T>()`/`Except<T>()` with a type that isn't a base class or interface of the bound type, or `As<object>()`. | Alias only real base types or interfaces. |
| `InvalidInjectionTargetException` | The target has no `[Inject]` fields (or only legacy-attribute fields and no fallback resolver). | Add `[Inject]` fields, or don't inject it. |
| `CyclicDependencyException` | The target's `[Inject]` fields lead back to its own type, possibly through the bindings of interface fields. | Break the cycle: move the shared part into a third service, or pass it in later. |
| `MapAlreadyRegisteredException` | `RegisterMap` got a map instance that is still registered (on any layer), or a map registered itself from its own `Construct`. Nothing was constructed; the earlier registration is untouched. | Register a new instance, or dispose the earlier handle first. A map component pairs `Awake`/`OnDestroy` or `OnEnable`/`OnDisable`. |
| `AlreadyInjectedException` | The object is injected (or pending) on another layer. | Dispose the first injection handle, or inject from the same layer. |
| `ExtinguishedHandleException` | A handle was used after it was disposed, or after its map or layer was removed; also when a disposed layer handle is passed to `Inject`, `RegisterMap` or `ResolveHandle`. | Check `IsExtinguished`, or take a new handle from the current layer. |
| `InvalidFallbackInstanceException` | The fallback resolver's `Resolve` returned `null` or the wrong type. | Fix the fallback resolver. |

## `[Inject]` field is `null`

- **The container created the object** (`Bind<T>()` or a factory): it never injects what it creates. Pass the
  dependencies through the factory, or let the object call `Injector.Inject(this, layer)`.
- **The injection handle was disposed**, or the map that supplied the field was removed: the field was cleared on
  purpose. Don't keep using the object past its layer.
- **It's a property** or has another attribute: only fields marked `[Inject]` are injected.
- **The field was read before `Inject` ran**, for example in another component's `Awake`.

## Wrong instance

- **Wrong layer**: a field gets the nearest binding going up from the layer passed in. Inject from the child layer to
  get its override.
- **Two bindings claim the type on one layer** (e.g. two `AsAll()`, or two instances of one map): the last registered
  wins, and a warning "binds types that are already bound on that layer" names them. Use `Except<T>()`, `As<T>()` or
  a child layer.
- **An `IDisposable` (or other .NET SDK interface) field fails** although the binding uses `AsAll()`: `AsAll()` skips
  .NET SDK interfaces. Inject your own interface, or add `.As<IDisposable>()`.
- **Expected a shared instance**: `AsTransient()` creates one per field and resolve, `AsCached()` one per requesting
  layer. Use `AsSingleton()`.
- **The fallback resolver keeps the type**: once a type was resolved through it, it stays with it even after a map binds
  it (a warning says so). See the `bis-fallback-migration` skill.

## Analyzer diagnostics

| Id | Meaning | Fix |
|---|---|---|
| BIS001 / BIS002 | `As<T>()` / `Except<T>()` with a type the bound type doesn't inherit or implement | Use a real base type or interface |
| BIS003 | Assignment to an `[Inject]` field, including an initializer | Remove it; only the injector sets the field |
| BIS004 / BIS005 | `ResolveHandle` handle discarded / never disposed | Keep it and dispose it (`using`) |
| BIS006 / BIS007 | `RegisterMap` handle discarded / never disposed | Store it, dispose it when the map should go |
| BIS008 / BIS009 | `Inject`/`DeferInjection` handle discarded / never disposed | Store it in a field, dispose in `OnDestroy`/`Dispose` |
| BIS010 | `Inject` on an object that can never have `[Inject]` fields (created in the call, sealed, no field in any derived type) | Add `[Inject]` fields or remove the call |
| BIS011 | `Inject` on a base type without `[Inject]` fields | Fine when the runtime type has them; otherwise add fields |
| BIS012 | `[Inject]` field not `readonly` | Make it `readonly` |
| BIS013 / BIS014 | `RegisterFallbackResolver` handle discarded / never disposed | Keep and dispose it |

"Handed off" counts as disposed: returning the handle, storing it in a field, passing it on or capturing it is fine.
Legacy inject attributes of a fallback resolver need the `bis.legacy_inject_attributes` analyzer option; in Unity it
goes in a `.globalconfig` (with `is_global = true`), not `.editorconfig`.

## Investigate

- **Window > Better Injection System > Inspector**: *Layers* shows every layer's maps, bindings and overrides;
  *Injections* shows, per field, the binding, map and layer that supplied it and the layer it was requested from;
  *Fallback resolver* shows what still goes through it. It never changes the container.
- `Injector.LayerContainsType<T>(layer)` tells whether the layer's bindings (not the fallback resolver) resolve `T`.

## More

- [Common mistakes](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/10-Common-Mistakes.md)
- [Analyzer rules](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md), with examples of each rule
- Samples: 13 All Or Nothing, 14 Cyclic Dependency.
