# Deferred injection

`Injector.DeferInjection(target, layer, callback, onFailed)` is `Inject` for objects that can exist before their
dependencies are registered, for example UI that is created while the save game is still loading.

```csharp
var welcome = new WelcomeMessage();
var injection = Injector.DeferInjection(welcome, root,
    callback: () => welcome.Show(),
    onFailed: exception => Debug.LogException(exception));

// Later: this registration completes the injection, then invokes the callback
var profileMap = Injector.RegisterMap<ProfileMap>(root);
```

## The lifecycle of a deferred injection

1. **Called.** If every `[Inject]` field can be resolved right now, the target is injected and `callback` runs
   before `DeferInjection` returns. Otherwise the injection is pending, and nothing is set on the target.
2. **Pending.** Every map registered on the layer or one of its parents, and registering a
   [fallback resolver](08-Fallback-Resolver.md), checks the pending injection again. The registration that makes
   every field resolvable injects the target. A fallback resolver with
   [legacy inject attributes](08-Fallback-Resolver.md#legacy-inject-attributes) adds the fields marked with them while
   it is registered; unregistering it removes them again, which can complete the injection, or fail it when no field
   is left.
3. **Completed.** `callback` runs after that registration has finished, outside the container lock, on the thread that
   registered. It may register maps, inject or dispose handles itself. From now on the handle behaves like one from
   `Inject`.
4. **Or failed.** If creating an instance throws while completing it, the target is left untouched, the handle is
   extinguished and `onFailed` gets the exception. It isn't retried. Failures never escape the map registration.
   Without `onFailed` they're logged.
5. **Or cancelled.** Disposing the handle, or the layer, while pending cancels it. `callback` is never invoked.

## Details that matter

- Only missing bindings are deferred. An invalid target or a cyclic dependency throws from `DeferInjection` right
  away.
- Deferring a target that is already pending on the same layer returns the same handle, and the new `callback` is
  not used. On another layer it throws an `AlreadyInjectedException`.
- `Inject` on a pending target throws the `InjectionFailedException` naming the missing fields, and the deferred
  injection stays pending.
- An exception thrown by `callback` itself is logged, not sent to `onFailed`, because the injection did succeed.

See the [Deferred Injection sample](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.2/Samples~/16_Deferred_Injection/README.md).

Next: [Handles and teardown](07-Handles-And-Teardown.md).
