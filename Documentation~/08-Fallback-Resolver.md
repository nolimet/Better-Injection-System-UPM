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

    // the old system's own [Inject], empty when there is none
    public IReadOnlyList<Type> LegacyInjectAttributes { get; } = new[] { typeof(OldSystem.InjectAttribute) };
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

One warning is logged per registration, the first time anything goes through the fallback: a type resolved through
it, or a field injected because of a legacy attribute (below). It names that first type or field and points to the
inspector, which lists the rest (see [Migrating with the inspector](#migrating-with-the-inspector)). A project
mid-migration can have hundreds of such types and fields; a warning for each would only teach people to clear the
console. A second warning is logged once per type the first time a layer binding is skipped because of rule 2, since
that binding not being used is a surprise worth seeing in the console.

## Legacy inject attributes

`LegacyInjectAttributes` lists the old system's own inject attributes. While the fallback resolver is registered, a
field marked with one of them is injected as if it were marked `[Inject]`, so classes written for the old system work
before their attributes are changed:

```csharp
public class ScoreLogger
{
    [OldSystem.Inject] private readonly ScoreService _score;   // injected while LegacyBridge is registered
}
```

- **They resolve like `[Inject]` fields**: bindings first, then the fallback resolver, all-or-nothing together with the
  target's other fields, and followed by the cycle check. The attribute only decides *whether* a field is injected,
  not *where* its value comes from.
- **Only fields.** Properties, methods and constructors with the attribute are ignored, and so are the attribute's own
  settings (an id, optional): every listed field is required.
- **Read once.** `RegisterFallbackResolver` reads the list once; later changes aren't seen. It throws an
  `ArgumentException` when the list is `null`, or contains `null` or a type that isn't an attribute, and nothing is
  registered then. Listing `InjectAttribute` itself changes nothing.
- **Part of the one warning.** A field injected because of a legacy attribute counts as using the fallback resolver:
  when it is the first thing to do so, the registration's one warning names the field and the attribute. Every such
  field is listed by the inspector. A field that also has `[Inject]` is a normal `[Inject]` field and doesn't count.
- **Only while registered.** Once the fallback resolver is unregistered, injections no longer see these fields: a
  target with only legacy fields throws an `InvalidInjectionTargetException`, and the others are injected without them.
  Fields that were already injected from a binding keep their value (fields from the fallback resolver are released, as
  below).
- **Deferred injections follow along.** Registering the fallback resolver makes a pending
  [deferred injection](06-Deferred-Injection.md) wait for its legacy fields as well. Unregistering it drops them again,
  which completes a pending injection that only waited for a legacy field, or fails one that has no injectable fields
  left (its `onFailed` gets the `InvalidInjectionTargetException`).
- **Tell the analyzer about them.** The analyzer can't see which fallback resolver is registered at runtime, so it only
  knows `[Inject]` until the project lists the same attributes in its `bis.legacy_inject_attributes` option (an
  `.editorconfig`, or a `.globalconfig`, which is what Unity reads). Then a legacy field gets no "never assigned"
  (CS0649) or CS8618 warning, and `Inject` on a target with only legacy fields isn't reported (BIS010/BIS011). The
  `readonly` and no-initializer rules (BIS012, BIS003) only check them with
  `bis.legacy_inject_attributes_apply_rules = true`. The analyzer can't check that the option matches
  `LegacyInjectAttributes`, so keep both lists in sync by hand. See the
  [analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md#legacy-inject-attributes).

  ```ini
  [*.cs]
  bis.legacy_inject_attributes = OldSystem.InjectAttribute
  ```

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
extinguished. Its legacy inject attributes stop counting (see [Legacy inject attributes](#legacy-inject-attributes)).
A later registration starts with a clean list of types and logs its own warning.

## Rules for implementing one

- Every member is called under the container lock: don't call back into `Injector` from them.
- `ForceReleased` may be raised from any thread, also from inside `Release`.
- `CanResolve` is called often, also just to check whether an injection could complete, so keep it cheap and free of
  side effects.

## Migrating with the inspector

In Unity, the *Fallback resolver* tab of the Inspector window (**Window > Better Injection System > Inspector**) lists
what the warning leaves out. In the editor, the menu path in the warning is a link: clicking it in the console opens the
window on this tab. The tab lists:
- every type that went through the fallback resolver, with the layers it was resolved on;
- the fields and handles it supplied, and the objects it was injected into (100 at a time, **Show 100 more** lists
  the next ones);
- whether any layer binds the type yet;
- its legacy inject attributes and every field injected because of one, which still has to be marked `[Inject]`.

A type no layer binds still needs a binding. A type that is bound keeps coming from the fallback resolver until it is
unregistered or stops resolving the type (see [When it is asked](#when-it-is-asked)), so that binding is ready to take
over. The *Injections* tab shows, per injected field, whether it came from the fallback resolver or from a binding, and
flags a field injected because of a legacy attribute.

See the [Fallback Resolver sample](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/17_Fallback_Resolver/README.md).

Next: [Unity patterns](09-Unity-Patterns.md).
