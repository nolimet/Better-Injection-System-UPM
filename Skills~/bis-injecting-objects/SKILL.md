---
name: bis-injecting-objects
description: Injects dependencies into classes and MonoBehaviours with Better Injection System ([Inject] fields, Injector.Inject, Injector.ResolveHandle, Injector.DeferInjection) and keeps and disposes the handles these return. Use when a class or component needs services, when resolving a single value or renting a pooled instance, or when an object may exist before the map it depends on, in a Unity project that uses com.nolimet.betterinjectionsystem.
metadata:
  package-version: "0.3.3"
---

# Injecting objects

Only fields are injected. Mark them `[Inject]`, call `Injector.Inject(target, layer)`, keep the handle it returns and
dispose it when the object goes away.

## Mark the fields

```csharp
using BetterInjectionSystem.Attributes;

public class Hud
{
    [Inject] private readonly ScoreService _score;
    [Inject] private readonly IAudioPlayer _audio;
}
```

- `private readonly`, no initializer: BIS012 warns on a writable field, BIS003 errors on any assignment, including
  `= null!`. The analyzer suppresses the "never assigned" and "non-nullable" compiler warnings, so add nothing else.
- Each field resolves by its exact declared type. `IAudioPlayer` needs a binding aliased `As<IAudioPlayer>()` (or
  `AsAll()`); `List<IAudioPlayer>` or an array needs a binding for exactly that type.
- Properties, methods and constructors are never injected. There is no `[Inject] void Construct(...)`.
- The target needs at least one `[Inject]` field (`InvalidInjectionTargetException`, BIS010/BIS011).

## Inject a plain class

```csharp
var hud = new Hud();
IInjectedObjectHandle injection = Injector.Inject(hud, layer);
// ...
injection.Dispose();   // fields back to null, transient instances disposed, pooled ones returned
```

A class the container creates (`Bind<Hud>()`) is **not** injected; see the `bis-maps-and-bindings` skill.

## Inject a component

```csharp
public class PlayerMover : MonoBehaviour
{
    [SerializeField] private float _speed = 5f;            // inspector values stay [SerializeField]
    [Inject] private readonly InputService _input;          // services are [Inject], never serialized
    private IInjectedObjectHandle _injection;

    private void Awake() => _injection = Injector.Inject(this, InjectionLayerManager.GetRootLayer());
    private void OnDestroy() => _injection.Dispose();     // safe even when the layer was disposed first
}
```

Inject from the layer the object belongs to: a level object injects from the level layer
(`InjectionLayerManager.GetLayer("Level")`), so it is released with the level and sees the level's overrides.

## Resolve one value

```csharp
using (var handle = Injector.ResolveHandle<Pathfinder>(layer))
    handle.GetInstance().FindPath(a, b);
```

- `ResolveHandle` finds the binding (or throws `ResolveFailedException`); the instance is created by the first
  `GetInstance()`, and later calls return the same one.
- Don't use the instance after disposing the handle: a pooled instance may already be rented to someone else, a
  transient is disposed.
- Pooled objects: rent with `ResolveHandle`, keep the handle with the object, dispose the handle to return it.

```csharp
IInjectionInstanceHandle<Bullet> rented = Injector.ResolveHandle<Bullet>(layer);
Bullet bullet = rented.GetInstance();
// when the bullet is done:
rented.Dispose();   // back into the pool
```

## Inject an object before its map exists

```csharp
var welcome = new WelcomeMessage();
_injection = Injector.DeferInjection(welcome, root,
    callback: () => welcome.Show(),
    onFailed: exception => Debug.LogException(exception));
```

- Injected immediately, with `callback` run before `DeferInjection` returns, when everything resolves already.
- Otherwise pending: nothing is set until a map registered on the layer or a parent makes every field resolvable.
  `callback` then runs after that registration, outside the container lock, and may use the injector.
- A failure while completing (a throwing factory) goes to `onFailed`, the target stays untouched, and it is not
  retried. Without `onFailed` it is logged.
- Disposing the handle, or the layer, cancels a pending injection without calling `callback`.
- Only missing bindings are deferred: an invalid target or a cycle still throws from `DeferInjection`.

Use it in Unity when a component's `Awake` may run before the map component's `Awake`. The alternative is an early
`[DefaultExecutionOrder]` on the map.

## Handles

| Returned by | Disposing it |
|---|---|
| `Inject`, `DeferInjection` (`IInjectedObjectHandle`) | clears the fields and releases their instances, or cancels a pending injection |
| `ResolveHandle<T>` (`IInjectionInstanceHandle<T>`) | releases the instance; nothing if `GetInstance()` was never called |

- Always keep a handle: store it in a field and dispose in `OnDestroy`/`Dispose`, or use `using`. Never discard it
  (BIS004/BIS008) or leave it in a local that is never disposed (BIS005/BIS009).
- `IsExtinguished` is `true` once disposed, or once its map or layer was removed. Using it then throws
  `ExtinguishedHandleException`; disposing it again does nothing.
- Removing a map clears the fields it supplied. When that clears every field of a target, its handle is extinguished
  and the target can be injected again.

## Injecting twice

- Same object, same layer: the existing handle is returned and a warning is logged.
- Same object, another layer: `AlreadyInjectedException`. Dispose the first injection first.

## If it throws

- `InjectionFailedException`: a field has no binding on that layer or its parents. Its `InnerExceptions` name every
  missing field. Check the alias, the layer, and that the map is registered before this call.
- `CyclicDependencyException`: the target's fields lead back to its own type. Break the cycle.
- More in the `bis-troubleshooting` skill.

## More

- [Injection](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/05-Injection.md),
  [Deferred injection](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/06-Deferred-Injection.md),
  [Handles and teardown](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/07-Handles-And-Teardown.md)
- Samples: 01 Hello Injection, 03 Resolver, 06 Pooling, 07 Transient Disposal, 13 All Or Nothing, 16 Deferred Injection.
