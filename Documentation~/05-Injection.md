# Injection

## Field injection: `Injector.Inject`

```csharp
public class Hud
{
    [Inject] private readonly ScoreService _score;
    [Inject] private readonly IAudioPlayer _audio;
}

var hud = new Hud();
var injection = Injector.Inject(hud, layer);   // sets both fields
// ...
injection.Dispose();                           // sets them back to null and releases their instances
```

- Every field marked `[Inject]` is set: public, private, `readonly` and inherited fields. Properties and methods are
  never injected. While a [fallback resolver](08-Fallback-Resolver.md#legacy-inject-attributes) is registered, fields
  marked with one of its legacy inject attributes count as `[Inject]` fields too.
- **Make them `readonly`, without an initializer.** Reflection can set `readonly` fields, and `readonly` stops the
  rest of your code from overwriting them (BIS012). An initializer such as `= null!` is an error (BIS003). The analyzer
  also suppresses the "never assigned" and "non-nullable uninitialized" compiler warnings on these fields.
- The target must be a class with at least one `[Inject]` field, otherwise an `InvalidInjectionTargetException` is
  thrown (the analyzer catches most cases, BIS010 and BIS011).
- **Each field is resolved by its declared type** (see [exact matching](02-Layers-And-Resolution.md#types-are-matched-exactly)).

## All-or-nothing

Before anything is created, every `[Inject]` field is looked up. If one can't be resolved, no field is set, no
instance is created, and one `InjectionFailedException` names the target, the layer and every missing field (each as a
`ResolveFailedException` in `InnerExceptions`). If creating an instance fails halfway (a throwing factory), the fields
already set are released again, so the target is left untouched.

## Resolving one value: `ResolveHandle<T>`

```csharp
using (var handle = Injector.ResolveHandle<ScoreService>(layer))
{
    var score = handle.GetInstance();
    // ...
}   // releases it: a transient is disposed, a pooled instance goes back to its pool
```

- The binding is looked up when `ResolveHandle` is called (throws `ResolveFailedException` if there is none), but the
  instance is only created by the first `GetInstance()`. After that, `GetInstance()` returns the same instance.
- Keep the handle for as long as you use the instance. Using the instance after disposing the handle is a bug: a
  pooled instance may already be rented to someone else.

## Cyclic dependencies

A target whose `[Inject]` fields lead back to its own type, through the fields of the field types, is rejected with a
`CyclicDependencyException` before anything is injected. Interface and abstract field types are followed to the type
the layer binds to them, so a cycle that only exists through the bindings is found too. The check runs once per type
(per layer for the binding-dependent part) and is cached.

## Injecting the same object twice

- On the same layer: returns the existing handle and logs a warning. The fields aren't set again.
- On a different layer: throws an `AlreadyInjectedException`. Dispose the first injection before injecting again.
- After the handle is disposed (or every map that provided its fields is removed), the object can be injected again.

## Performance

Reflection data per type is cached, so only the first injection of a type pays for reflection. A resolve is one
dictionary lookup on the layer. Everything goes through one lock, so heavy multithreaded injection serializes.

Next: [Deferred injection](06-Deferred-Injection.md).
