# Lifetimes and ownership

The lifetime decides how many instances exist, and who disposes them (when they implement `IDisposable`).

| Lifetime | Instances | Disposed by |
|---|---|---|
| `AsSingleton()` | one per binding, created on first use | the binding, when the map is removed |
| `AsTransient()` | a new one on every resolve or injected field | the handle, when the handle or injection is released |
| `AsCached()` | one per layer that resolves it | the binding, when that layer or the map is removed |
| `AsPooled(maxPoolSize, poolWarmup)` | rented from a pool, a new one when the pool is empty | returned to the pool on release, disposed when the pool is full or the map is removed |
| `Bind(instance).AsSingleton()` | the instance you passed | never, the container didn't create it |
| fallback resolver | whatever the fallback returns | never by the container, it calls `Release` on the fallback ([details](08-Fallback-Resolver.md)) |

`.NonLazy()` after `AsSingleton()` or `AsPooled(...)` creates the singleton, or fills the pool with `poolWarmup`
instances, while the map is registered instead of on first use. Use it for expensive services you'd rather create
during loading.

## Things that surprise people

- **"Cached" means per requesting layer, not per map layer.** A cached binding on the root, resolved from two child
  layers, gives each child its own instance. Disposing a child disposes the instance created for it.
- **A singleton belongs to its binding, not to a layer.** Resolving it from a child layer returns the same instance
  as resolving from the layer that has the map.
- **Releasing a handle never disposes a singleton or cached instance.** Only removing the map (or, for a cached
  instance, its layer) does, and only once, however many handles were open.
- **The pool has no hard limit.** `maxPoolSize` is how many idle instances are kept. Renting from an empty pool creates
  a new instance. Returning one to a full pool disposes it.
- **A transient is owned by exactly one handle or field.** Each injected transient field gets its own instance, and
  releasing that injection disposes it.
- **Disposal order on map removal:** the map's bindings are disposed first, in reverse order of binding. Then the
  remaining handles and injected fields of the map are released. A singleton therefore still has its `[Inject]` fields
  inside its own `Dispose`.

## Choosing a lifetime

- A service with state that the whole scope shares (score, save system, audio): `AsSingleton()`, on the layer whose
  lifetime matches the service.
- Something cheap and stateful per user (a builder, a request object): `AsTransient()`, and dispose the handle.
- One instance per scene or level from a single root binding: `AsCached()`.
- Frequently created and destroyed objects (projectiles, enemies): `AsPooled(...)`, rented through `ResolveHandle` and
  returned by disposing the handle.
- Scene objects, `ScriptableObject`s, configuration: `Bind(instance).AsSingleton()`.

Next: [Injection](05-Injection.md).
