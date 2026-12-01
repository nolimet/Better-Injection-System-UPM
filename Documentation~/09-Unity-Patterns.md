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

- Install from OpenUPM, a git URL or a tarball (see the [main README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.2/README.md#unity-package)).
- The analyzer ships as a DLL in the package and runs in every assembly that references `BetterInjectionSystem`.
- **Window > Better Injection System > Inspector** shows the live layers, maps and bindings.
- The samples can be imported from the Package Manager, one by one.

Next: [Common mistakes](10-Common-Mistakes.md).
