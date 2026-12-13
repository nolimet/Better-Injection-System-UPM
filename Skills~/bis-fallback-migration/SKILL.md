---
name: bis-fallback-migration
description: Migrates a Unity project from another DI container or service locator (Zenject, Extenject, VContainer, a custom locator) to Better Injection System, step by step, with an IFallbackResolver bridge, legacy inject attributes and the bis.legacy_inject_attributes analyzer option. Use when replacing an old injection system, writing or changing an IFallbackResolver, or moving services from the old system into maps in a project that uses com.nolimet.betterinjectionsystem.
metadata:
  package-version: "0.3.3"
---

# Migrating with a fallback resolver

An `IFallbackResolver` is asked for every type no layer binds, so the old system keeps supplying what hasn't been moved
yet. Migrate one service at a time and remove the fallback resolver when nothing goes through it anymore.

## Translate the old API

| Old container | Better Injection System |
|---|---|
| installer / `LifetimeScope.Configure` | a map: a class implementing `IInjectionMap`, registered with `Injector.RegisterMap` |
| `Bind<IFoo>().To<Foo>().AsSingle()` | `container.Bind<Foo>().As<IFoo>().AsSingleton()` |
| `AsTransient()` | `container.Bind<Foo>().AsTransient()` |
| `Bind<Foo>().FromInstance(foo)` / `RegisterInstance` | `container.Bind(foo).AsSingleton()` |
| `FromMethod` / `Register(_ => new Foo(...))` | `container.Bind(() => new Foo(...)).AsSingleton()` |
| `FromComponentInHierarchy` | a `[SerializeField]` reference on a map component, bound with `Bind(instance)` |
| memory pool | `container.Bind<Foo>().AsPooled(maxPoolSize, warmup)`, rented with `ResolveHandle`, returned by disposing it |
| sub-container / child scope | `InjectionLayerManager.AddLayer(parent, name)` |
| `container.Resolve<Foo>()` | `using var h = Injector.ResolveHandle<Foo>(layer); h.GetInstance()` |
| `container.Inject(obj)` | `_handle = Injector.Inject(obj, layer)`, disposed later |
| `[Inject] Foo Foo { get; set; }`, `[Inject] void Construct(Foo foo)`, constructor injection | `[Inject] private readonly Foo _foo;` |
| `SceneContext` / `ProjectContext` | a map component on the root layer, one per scene on a child layer |

Things with no equivalent: constructor, property and method injection, conditional bindings (`WhenInjectedInto`),
identifiers (`WithId`), collection injection (`List<IFoo>` of every binding), signals. Model these explicitly: a
factory that passes dependencies, a separate type per id, a registry service.

## 1. Bridge the old system

```csharp
public sealed class LegacyBridge : IFallbackResolver
{
    public event Action<object> ForceReleased;                      // raise when the old system drops an instance itself
    public bool CanResolve(Type type) => OldLocator.Has(type);       // cheap, no side effects, never creates anything
    public object Resolve(Type type) => OldLocator.Get(type);        // non-null and assignable to type
    public void Release(Type type, object instance) { }              // called once per successful Resolve
    public IReadOnlyList<Type> LegacyInjectAttributes { get; } = new[] { typeof(OldSystem.InjectAttribute) };
}

public sealed class LegacyBridgeComponent : MonoBehaviour
{
    private IFallbackResolverHandle _fallback;
    private void Awake() => _fallback = Injector.RegisterFallbackResolver(new LegacyBridge());
    private void OnDestroy() => _fallback.Dispose();
}
```

- Every member runs under the container lock: never call `Injector` from them.
- Only one fallback resolver can be registered (`InvalidOperationException`).
- `LegacyInjectAttributes`: the old system's inject attribute(s), so classes not migrated yet are still injected.
  Return an empty list when there are none; `null` or a non-attribute type throws `ArgumentException`.
- The container never creates, caches or disposes fallback instances: the old system owns them.

## 2. Tell the analyzer about the legacy attributes

Without this, legacy-attribute fields get the compiler's "never assigned" warning. In Unity, in
`Assets/Default.globalconfig` (or a `.globalconfig` next to an assembly definition; Unity ignores `.editorconfig`):

```ini
is_global = true
bis.legacy_inject_attributes = OldSystem.InjectAttribute
# optional: also apply BIS003/BIS012 to those fields
bis.legacy_inject_attributes_apply_rules = true
```

Use full metadata names, `+` before a nested type (`OldSystem.Container+InjectAttribute`). A wrong name is ignored
silently. List exactly the attributes `LegacyInjectAttributes` returns; never `#pragma` the warnings away.

## 3. Move services one at a time

For each service:

1. Bind it in a map on the right layer (see the `bis-maps-and-bindings` skill).
2. Remove it from the old system, so `CanResolve` returns `false` for it. **A type resolved through the fallback
   resolver keeps coming from it**, even after a map binds it, until `CanResolve` returns `false` or the fallback
   resolver is unregistered (a warning says when a binding is skipped this way).
3. Change its consumers: `[OldSystem.Inject]` → `[Inject] private readonly`, `Resolve` calls → `ResolveHandle`, and
   make sure every injection handle is kept and disposed.

Classes may mix both attributes during the migration; injection stays all-or-nothing across both.

## 4. Track what is left

- The console logs **one** warning per registration, the first time anything goes through the fallback resolver. Don't
  expect one per type.
- **Window > Better Injection System > Inspector**, *Fallback resolver* tab: every type that still goes through it,
  the layers, the fields and handles it supplied and the objects it was injected into, whether a layer binds the type
  yet, and every field injected because of a legacy attribute. The warning's menu path is a link that opens this tab.

## 5. Remove the bridge

When the tab lists nothing: dispose the fallback resolver handle, delete the bridge, the old attribute from
`LegacyInjectAttributes`, and the `bis.legacy_inject_attributes` option. A class still marked only with the old
attribute then throws `InvalidInjectionTargetException` on `Inject`, so the analyzer and the tests show what was missed.

## More

- [Fallback resolver](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/08-Fallback-Resolver.md),
  [Common mistakes](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/10-Common-Mistakes.md)
- [Legacy inject attributes in the analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md#legacy-inject-attributes)
- Sample: 17 Fallback Resolver.
