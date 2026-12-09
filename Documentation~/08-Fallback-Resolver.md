# Fallback resolver

An `IFallbackResolver` is asked for the types that no layer binds. It exists to bridge to an older injection system or
service locator while code migrates away from it, and can also add a custom way of resolving types.

```csharp
public class LegacyBridge : IFallbackResolver
{
    public event Action<object> ForceReleased;   // raise when the old system drops an instance on its own

    public bool CanResolve(Type type) => OldLocator.Has(type);           // must not create anything
    public object Resolve(Type type) => OldLocator.Get(type);            // non-null, assignable to type
    public void Release(Type type, object instance) => OldLocator.Unref(instance);
}

private IFallbackResolverHandle _fallback;
private void Awake()     => _fallback = Injector.RegisterFallbackResolver(new LegacyBridge());
private void OnDestroy() => _fallback.Dispose();
```

## When it is asked

1. Bindings always come first: the layer and its parents. Without a binding, `CanResolve(type)` is asked. When it
   returns `true`, the instance comes from `Resolve(type)`. The type is the `[Inject]` field's declared type, or the
   `T` of `ResolveHandle<T>`.
2. **Once a type has been resolved through the fallback, it stays with the fallback**, also after a layer binds it.
   Otherwise objects resolved before and after the binding would hold instances from two different systems. The
   binding takes over once the fallback's `CanResolve` returns `false` for that type, or the fallback is unregistered.
3. Only one fallback resolver can be registered. A second `RegisterFallbackResolver` throws an
   `InvalidOperationException`.

Warnings are logged the first time a type is resolved through the fallback, and the first time a layer binding is
skipped because of rule 2. Together they list what still has to be migrated.

## Ownership: the fallback decides

The container never caches, creates or disposes fallback instances, and asks `CanResolve` on every resolve.

- `Release(type, instance)` is called **exactly once for every successful `Resolve`**, when the field or handle that
  holds it is released, so a reference count in the old system stays correct.
- `ResolveHandle<T>` is lazy: `Resolve` is called by the first `GetInstance()`. A handle that never got its instance
  releases nothing.
- When the old system drops an instance itself, it raises `ForceReleased(instance)`. The injector then lets go of it
  like it does when a map is removed: every `[Inject]` field holding it is set to `null` (an injection with no fields
  left is extinguished) and every instance handle holding it is extinguished. `Release` is not called for those.

## Failures

- Injection stays all-or-nothing: `CanResolve` is checked for every field before anything is resolved.
- If `Resolve` throws, returns `null` or returns the wrong type (an `InvalidFallbackInstanceException`), the target is
  left untouched and the instances already resolved through the fallback are released. A wrong instance is handed back
  through `Release` too.
- Pending [deferred injections](06-Deferred-Injection.md) count fallback types as resolvable, and registering the
  fallback completes the ones it can.
- The cycle check doesn't follow types resolved through the fallback.

## Unregistering

Disposing its handle, or `ClearRootLayer()`, unregisters the fallback resolver. Everything resolved through it is
released (`Release` is called for each instance), those fields are set to `null`, and their instance handles are
extinguished. A later registration starts with a clean list of types.

## Rules for implementing one

- Every member is called under the container lock: don't call back into `Injector` from them.
- `ForceReleased` may be raised from any thread, also from inside `Release`.
- `CanResolve` is called often, also just to check whether an injection could complete, so keep it cheap and free of
  side effects.

## Migrating with the inspector

In Unity, the *Fallback resolver* tab of the Inspector window (**Window > Better Injection System > Inspector**) lists:
- every type that went through the fallback resolver, with the layers it was resolved on;
- the fields and handles it supplied;
- whether any layer binds the type yet.

A type no layer binds still needs a binding. A type that is bound keeps coming from the fallback resolver until it is
unregistered or stops resolving the type (see [When it is asked](#when-it-is-asked)), so that binding is ready to take
over. The *Injections* tab shows, per injected field, whether it came from the fallback resolver or from a binding.

See the [Fallback Resolver sample](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.0/Samples~/17_Fallback_Resolver/README.md).

Next: [Unity patterns](09-Unity-Patterns.md).
