# 16 Deferred Injection

`Injector.DeferInjection` injects an object whose bindings aren't registered yet, as soon as a map provides them. The
sample also shows a cancelled and a failed deferred injection.

**Use it when** objects can be created before the services they need, e.g. UI that exists while a profile or save
game is still loading.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **DeferredInjection** component (optionally change **Loading Time**).
3. Press Play.

## Expected output

```
Loading the profile, welcome message is injected: False
Offline welcome message failed: The profile could not be loaded
Offline handle is extinguished: True, injected: False
```

and after the loading time:

```
Welcome back, Player One
```

`Never logged` never shows up.

## Walkthrough

- **Pending:** nothing binds `PlayerProfile` yet, so `DeferInjection(welcome, root, callback)` doesn't throw. It
  returns a handle and leaves the target untouched until every `[Inject]` field can be resolved.
- **Completed by a map:** after the loading time `ProfileMap` is registered. That registration completes the pending
  injection and then invokes the callback, which logs the welcome message. The callback runs after the registration,
  outside the container lock, so it may register maps or inject objects itself.
- **Cancelled:** disposing the handle of a pending injection cancels it, and its callback is never invoked.
- **Failed:** on a separate layer, `BrokenProfileMap` binds `PlayerProfile` with a factory that throws. Completing the
  injection fails, so `onFailed` is invoked instead of the callback. The exception doesn't escape `RegisterMap`, the
  target is left untouched, the handle is extinguished, and the failed injection is not retried.
- If `DeferInjection` can inject right away, it does, and invokes the callback before returning. Only missing bindings
  are deferred: an invalid target or a cyclic dependency still throws immediately.
- `OnDestroy` disposes the handle, which also cancels the injection if the object is destroyed before the profile
  loads.

## Files

- `DeferredInjection.cs`: the three deferred injections.
- `PlayerProfile.cs`: `PlayerProfile`, `WelcomeMessage`, `ProfileMap` and `BrokenProfileMap`.
