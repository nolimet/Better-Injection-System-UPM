# Handles and teardown

The system is built so that every effect can be undone exactly, by disposing the handle of the call that caused it.
Nothing is garbage collected out of the container. If you lose a handle, what it represents stays until its map,
layer or the root layer is torn down.

## What each dispose undoes

**Injected object handle** (`Inject`, `DeferInjection`): every field is set back to `null`. Each field's instance is
released as its lifetime says (transient disposed, pooled returned, singleton and cached left alone, fallback instance
handed back with `Release`). A pending deferred injection is cancelled.

**Instance handle** (`ResolveHandle<T>`): the instance is released the same way. A handle that never called
`GetInstance()` releases nothing.

**Map handle** (`RegisterMap`):
1. The map's bindings are removed from the layer, and every child layer's resolution table is rebuilt, so parent
   bindings that were overridden become visible again.
2. `Deconstruct()` is called.
3. The bindings are disposed in reverse order of binding: singletons, cached instances and idle pooled instances.
4. Every instance handle and injected field that came from this map is released, and those fields are set to `null`.
   An injected object whose fields have *all* been cleared this way has its handle extinguished, and it can be injected
   again. An object that still has fields from another map keeps its handle, with only this map's fields cleared.

If a `Dispose` throws, the rest is still released and the map is gone anyway. One failure is rethrown as is, several
together in an `AggregateException`.

**Layer handle** (`AddLayer`): the child layers first, then the layer's maps (as above), its pending deferred
injections, and the instances cached for it.

**Root layer:** can't be disposed through a handle, use `InjectionLayerManager.ClearRootLayer()`.

**Fallback resolver handle:** see [Fallback resolver](08-Fallback-Resolver.md#unregistering).

## Disposed handles

`IsExtinguished` is `true` once a handle is disposed, or released because its map or layer went away. Using it then
throws an `ExtinguishedHandleException`. Disposing it again does nothing, so it's safe to dispose handles in
`OnDestroy` even when the layer was torn down first.

## Patterns

```csharp
// Short use: using
using (var handle = Injector.ResolveHandle<Pathfinder>(layer))
    handle.GetInstance().FindPath(a, b);

// Lifetime of a component: store and dispose in OnDestroy
private IInjectedObjectHandle _injection;
private void Awake()     => _injection = Injector.Inject(this, InjectionLayerManager.GetRootLayer());
private void OnDestroy() => _injection.Dispose();
```

The analyzer reports handles that are discarded (BIS004, BIS006, BIS008, BIS013) or stored in a local and never
disposed (BIS005, BIS007, BIS009, BIS014).

Next: [Fallback resolver](08-Fallback-Resolver.md).
