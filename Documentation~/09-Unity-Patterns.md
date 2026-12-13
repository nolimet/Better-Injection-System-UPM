# Unity patterns

## Map components

A map is not an installer: it isn't run once to fill a container, it's registered on a layer and stays there, with
its bindings and everything resolved from them, until its handle is disposed. A map component is a `MonoBehaviour`
that is also an `IInjectionMap`, so its lifetime follows the GameObject: it registers itself and removes itself when
destroyed:

```csharp
[DefaultExecutionOrder(-2000)]   // before anything that injects from this layer
public class AppMap : MonoBehaviour, IInjectionMap
{
    [SerializeField] private GameSettings _settings;   // a ScriptableObject assigned in the inspector

    private IInjectionMapHandle _mapHandle;

    private void Awake() => _mapHandle = Injector.RegisterMap(this, InjectionLayerManager.GetRootLayer());

    public void Construct(DiContainer container)
    {
        container.Bind(_settings).AsSingleton();
        container.Bind<SoundEffects>().AsSingleton().NonLazy();
    }

    public void Deconstruct() { }

    private void OnDestroy() => _mapHandle.Dispose();
}
```

- **Execution order matters.** `Inject` throws when a binding isn't registered yet. Give map components an early
  `[DefaultExecutionOrder]`, or use [deferred injection](06-Deferred-Injection.md) for objects that may wake up first.
- **Components can't be created by the container.** `Bind<T>()` needs `new T()`, which doesn't work for a
  `MonoBehaviour`. Bind scene objects and assets as instances with `Bind(instance).AsSingleton()`.

## Scene and level layers

Give each scene (or level) its own child layer, so everything it registers and injects goes away with it:

```csharp
public class SceneMap : MonoBehaviour, IInjectionMap
{
    [SerializeField] private string _layerName = "Scene";
    private IInjectionLayerHandle _layer;
    private IInjectionMapHandle _mapHandle;

    private void Awake()
    {
        _layer = InjectionLayerManager.AddLayer(InjectionLayerManager.GetRootLayer(), _layerName);
        _mapHandle = Injector.RegisterMap(this, _layer);
    }

    public void Construct(DiContainer container) { /* scene bindings */ }
    public void Deconstruct() { }

    private void OnDestroy()
    {
        _mapHandle.Dispose();
        _layer.Dispose();   // releases everything injected from the scene layer
    }
}
```

Objects in the scene find their layer by name (`InjectionLayerManager.GetLayer("Scene")`) and inject from it. Layer
names are unique, so two scenes loaded additively need different names.

A component can only be registered once at a time: registering `this` again before its handle is disposed throws a
`MapAlreadyRegisteredException`. Pair the calls, `Awake` with `OnDestroy` as above, or `OnEnable` with `OnDisable`.

## Injecting components

```csharp
public class PlayerMover : MonoBehaviour
{
    [Inject] private readonly InputService _input;
    private IInjectedObjectHandle _injection;

    private void Awake()     => _injection = Injector.Inject(this, InjectionLayerManager.GetRootLayer());
    private void OnDestroy() => _injection.Dispose();
}
```

- Inject in `Awake` (or `Start`) and dispose in `OnDestroy`. Disposing an extinguished handle does nothing, so the
  order in which a scene's objects are destroyed doesn't matter.
- `[Inject]` fields aren't serialized by Unity. Keep `[SerializeField]` for inspector values and `[Inject]` for
  services.

## Domain reload and play mode

The container is static. With "Enter Play Mode Options" and domain reload disabled, it survives between play sessions.
Call `InjectionLayerManager.ClearRootLayer()` when the application starts, or when it quits, so a new session doesn't
start with old maps.

## The package

- Install from OpenUPM, a git URL or a tarball (see the [main README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/README.md#unity-package)).
- The analyzer ships as a DLL in the package and runs in every assembly that references `BetterInjectionSystem`.
- **Window > Better Injection System > Inspector** shows the injection system without changing it, from snapshots
  that are refreshed when something changes:
  - **Layers**: the layer tree, each layer's maps and bindings, the types it overrides from an ancestor and every type
    it resolves with the layer the binding comes from.
  - **Injections**: every injected object and, per field, the binding, map and layer that supplied it, the layer it
    was requested from, and the instance (the same instance has the same `#number` everywhere).
  - **Fallback resolver**: what went through the [fallback resolver](08-Fallback-Resolver.md) and what is left to
    migrate. The fallback resolver's console warning links here: clicking the menu path in it opens this tab.

  Snapshots hold injected objects weakly and never create the root layer, an instance or a handle. They also never
  call the fallback resolver, so opening the window can't change what your code sees. What the container records for
  them is compiled in only in the editor, development builds, debug builds or with `BIS_DIAGNOSTICS` defined, so a
  release player pays nothing for the window. See the [main README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/README.md#inspector-window) for the details.
- The samples can be imported from the Package Manager, one by one.
- For AI coding agents the package ships [`AGENTS.md`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/AGENTS.md) at its root and agent skills
  in `Skills~/`. Agents don't look inside packages for skills: **Window > Better Injection System > Install Agent
  Skills** copies them into the project's `.claude/skills/` or `.agents/skills/`. Install them again after updating the
  package. See the [main README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/README.md#agent-instructions-and-skills).

Next: [Common mistakes](10-Common-Mistakes.md).
