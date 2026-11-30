# BetterInjectionSystem

A dependency injection system for .NET applications and Unity. It is built around **layers** that can be torn down as a
whole: dispose a layer, or clear the root layer, and everything that was registered, resolved and injected through it is
unwound again.

The system is deliberately strict. If a single `[Inject]` field of an object cannot be resolved, the whole injection is
rejected before a single field is set. Mistakes surface immediately instead of as a `null`
somewhere later, and a Roslyn analyzer catches a part of them before the code even runs.

## Requirements

**Using the library**
- A runtime that supports **.NET Standard 2.1**: .NET Core 3.0+ / .NET 5+, Mono 6.4+ or Unity 2021.2+.
- For Unity, the Unity package (see [Unity package](#unity-package)), which needs Unity **6000.0** or newer. It is
  validated against Unity **6000.6**.

**Working on the repository**
- **.NET SDK 11** (the tests and benchmarks target `net9.0`, `net10.0` and `net11.0`, the Unity exporter targets
  `net11.0`). With the .NET 9 and 10 runtimes as well to run every target.
- **JetBrains Rider** for the shared run configurations (`.run/`). Everything also works from the `dotnet` CLI.
- **Unity Hub** with the editor version of `UnityValidation/ProjectSettings/ProjectVersion.txt`, only for the Unity
  projects (`BetterInjectionSystem.Samples.Unity`, `BetterInjectionSystem.Editor.Unity` and `UnityValidation`).

## Quick start

```csharp
// 1. A map describes the bindings
public class GameMap : IInjectionMap
{
    public void Construct(DiContainer container)
    {
        container.Bind<ScoreService>().AsSingleton();
        container.Bind<AudioPlayer>().As<IAudioPlayer>().AsTransient();
    }

    public void Deconstruct() { }
}

// 2. A target marks its dependencies with [Inject]
public class Player
{
    [Inject] private ScoreService _score;
    [Inject] private IAudioPlayer _audio;
}

// 3. Register the map on a layer and inject
var root = InjectionLayerManager.GetRootLayer();
using var map = Injector.RegisterMap<GameMap>(root);

var player = new Player();
using var injection = Injector.Inject(player, root);

// Or resolve a single value
using var handle = Injector.ResolveHandle<ScoreService>(root);
var score = handle.GetInstance();
```

Every call returns a handle. Disposing the handle undoes what the call did: an injection handle clears the injected
fields, a map handle removes its bindings, a layer handle disposes the layer with everything in it.

**How it works**: the [explainers in `Documentation/`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Documentation~/README.md) go through the mental model behind the
system (layers, maps, lifetimes, handles, deferred injection, the fallback resolver, Unity patterns) and the mistakes
that come up most, written for people and AI agents new to the code. The Unity package and the Unity export ship them
in a `Documentation~` folder, which Unity doesn't import.

## Injector features

### Layers
- **Root layer and child layers.** `InjectionLayerManager.GetRootLayer()` and `AddLayer(parent)` build a tree of layers,
  e.g. one for the application, one per scene and one per level.
- **Branching.** A layer can have any number of children, so independent parts of the application each get their own
  branch.
- **Inheritance with overrides.** A layer resolves its own bindings and those of all its parents. A binding for the same
  type in a child layer takes precedence over the parent's.
- **Named layers.** Pass a name to `AddLayer` and look it up later with `GetLayer(name)` or `TryGetLayer(name, out layer)`.
- **Tear-down.** Disposing a layer disposes its children, its maps and everything injected through it.
  `InjectionLayerManager.ClearRootLayer()` resets the whole system, including unregistering the
  [fallback resolver](#fallback-resolver).

### Maps
- **Bindings are grouped in maps** (`IInjectionMap`). `Construct` binds the types, `Deconstruct` is called when the map
  is removed.
- **Validated on registration.** A map without bindings, or with a binding without a lifetime, is rejected and its
  `Deconstruct` is called, so a half registered map never stays behind.
- **Nested maps.** A map may register other maps from its `Construct`.
- **`UnBind<T>()`** removes a binding again from within a map.

### Bindings
| Binding | Description |
|---|---|
| `Bind<T>()` | Creates `T` with its parameterless constructor |
| `Bind(() => new T(...))` | Creates `T` with a factory method |
| `Bind(instance)` | Binds an existing instance, always as a singleton |

### Lifetimes
| Lifetime | Behaviour |
|---|---|
| `AsSingleton()` | One shared instance, disposed (`IDisposable`) once when its map is released, never when a handle or injection is released |
| `AsTransient()` | A new instance on every resolve, disposed (`IDisposable`) when its handle is released |
| `AsCached()` | One instance per layer, disposed when that layer or the map is released |
| `AsPooled(maxPoolSize, poolWarmup)` | Instances are rented from a pool and returned when their handle is released |
| `.NonLazy()` | After `AsSingleton()` or `AsPooled()`: create the singleton or warm up the pool while registering, instead of on first use |

### Aliases
- **`As<TInterface>()`** makes a binding resolvable as its base classes or interfaces (up to four type arguments, or
  `As(params Type[])`). The bound type itself always stays resolvable.
- **`AsAll()`** registers every base class and interface of the type at once, **`Except<T>()`** leaves specific ones out
  again.
- Passing a type that is not a base type or interface of the bound type, or `null`, throws an
  `InvalidArgumentTypeException`, and the analyzer reports it at compile time (BIS001 / BIS002). The bound type itself
  counts as such a type too.
- **`object` can't be an alias.** `As<object>()` throws, so nothing is ever resolved by the foundational type.
  `Except<object>()` is allowed, since every type derives from it, but changes nothing because `AsAll()` never adds it.
- Excluding a valid base type that isn't registered, for instance one already excluded, does nothing.

### Injection and resolving
- **Field injection.** `Injector.Inject(target, layer)` sets every `[Inject]` field, including private, readonly and
  inherited ones.
- **A target needs at least one `[Inject]` field.** Injecting an object without any throws an
  `InvalidInjectionTargetException`, and the analyzer reports it at compile time where it can (BIS010 / BIS011).
- **Single values.** `Injector.ResolveHandle<T>(layer)` resolves one value, `GetInstance()` returns it.
- **`Injector.LayerContainsType<T>(layer)`** checks whether a type can be resolved from a layer's bindings. It doesn't
  ask the fallback resolver.
- **All or nothing.** Every `[Inject]` field is checked before anything is resolved or set, so a field that cannot be
  resolved fails the whole injection without touching the target or creating any instances. Every field that failed is
  reported in one `InjectionFailedException`, which names the target, the layer and each missing field.
- **Cyclic dependency detection.** A target whose `[Inject]` fields lead back to itself is rejected with a
  `CyclicDependencyException`, before anything is injected. A field declared as an interface or abstract class is followed
  to the type the layer binds to it, so a cycle that only exists through the bindings is found too, and the same target
  can be cyclic on one layer and fine on another that binds a different implementation.
- **Reflection cache.** The injectable fields and the cycle check of a type are computed once and reused for every later
  injection of that type, which makes injection 4.5 to 14 times faster (see the benchmarks).
  The part of the cycle check that goes through interface or abstract fields depends on the layer, so each layer caches
  it per type and runs it again only after a map registered or removed on the layer or one of its parents changes its
  bindings.
- **Thread safe.** All registration, resolving and injection goes through one lock.

### Deferred injection
`Injector.DeferInjection(target, layer, callback, onFailed)` injects a target whose bindings may not be registered yet,
e.g. an object that is created before the map it depends on.

```csharp
var player = new Player();
var injection = Injector.DeferInjection(player, root,
    callback: () => player.StartGame(),
    onFailed: exception => Debug.LogException(exception));

// Later, the map that binds ScoreService and IAudioPlayer completes the injection and invokes the callback
using var map = Injector.RegisterMap<GameMap>(root);
```

- **Right away when possible.** When every `[Inject]` field can be resolved, the target is injected like `Inject` and
  `callback` is invoked before `DeferInjection` returns.
- **Otherwise pending.** Nothing is set on the target until every field can be resolved. Each map registered on the layer
  or one of its parents checks the pending injection again, and the one that completes it injects the target.
- **The callback runs after the registration.** It is invoked once the map registration has finished, outside the
  container lock and on the thread that registered the map, so it may register maps, inject or dispose handles itself.
- **Failures don't escape the map registration.** When completing the injection fails, for instance because a factory
  throws, the target is left untouched, the handle is extinguished and `onFailed` is invoked instead of `callback`. A
  failed injection is not retried. Without `onFailed`, when it throws, or when `callback` itself throws, the exception is
  logged (`Debug.LogException` in Unity, the console in .NET).
- **Only missing bindings are deferred.** An invalid target or a cyclic dependency still throws from `DeferInjection`.
  A cycle through an interface or abstract field that isn't bound yet can't be seen then, it fails the injection once the
  map that closes it is registered (`onFailed` gets the `CyclicDependencyException`).
- **Cancelling.** Disposing the returned handle cancels a pending injection, or releases the fields once injected.
  Disposing the layer cancels it without invoking `callback`.
- **A pending target is not injected yet.** Deferring it again on the same layer returns the existing handle without
  invoking the new callback. `Inject` on it throws the `InjectionFailedException` naming the missing fields, and the
  deferred injection stays pending. Either on another layer throws an `AlreadyInjectedException`.

### Fallback resolver
`Injector.RegisterFallbackResolver(resolver)` registers an `IFallbackResolver` that the injector asks for types no layer
binds. It's meant to bridge to an older injection system while migrating away from it, and can be used for any custom
way of resolving types.

```csharp
public class LegacyBridge : IFallbackResolver
{
    public event Action<object> ForceReleased;               // raise when the old system drops an instance itself
    public bool CanResolve(Type type) => OldLocator.Has(type);
    public object Resolve(Type type) => OldLocator.Get(type);
    public void Release(Type type, object instance) { }       // the injector no longer uses the instance
}

using var fallback = Injector.RegisterFallbackResolver(new LegacyBridge());
```

- **Bindings first.** `ResolveHandle`, `Inject` and `DeferInjection` look for a binding in the layer and its parents
  first. Only for a type without one, `CanResolve` is asked, and when it returns `true` the instance comes from
  `Resolve`. Without a fallback resolver nothing changes. It is asked for the requested type: the `[Inject]` field's
  type or the type argument of `ResolveHandle<T>`.
- **One at a time.** Registering a second fallback resolver throws an `InvalidOperationException`, dispose the handle of
  the first one before registering another.
- **A type stays with the fallback resolver.** Once a type has been resolved through the fallback resolver it keeps
  resolving through it, also when a layer binds it later, so objects resolved before and after the binding don't get
  instances from two systems. The binding is used again once the fallback resolver no longer resolves the type
  (`CanResolve` returns `false`) or is unregistered.
- **Warnings.** The first time a type is resolved through the fallback resolver a warning is logged
  (`Debug.LogWarning` in Unity, the console in .NET), and again the first time a layer binding of such a type is
  skipped, so it's visible what still has to be migrated. Re-registering a fallback resolver starts over.
- **The fallback resolver owns its instances.** The injector doesn't cache, create or dispose them, `CanResolve` is
  asked on every resolve. `Release(type, instance)` is called exactly once for every successful `Resolve`, when the
  field or instance handle holding it is released, so a reference count in the fallback resolver stays correct.
  `ResolveHandle` is lazy like any handle: `Resolve` is only called by `GetInstance`, and a handle that never got its
  instance releases nothing.
- **Released by the fallback resolver.** Raising `ForceReleased(instance)` makes the injector let go of the instance like
  releasing a map does: every `[Inject]` field holding it is set to `null` (an injection handle without fields left is
  extinguished) and every instance handle holding it is extinguished. `Release` isn't called for those.
- **All or nothing still holds.** `CanResolve` is checked for every field before anything is resolved. When `Resolve`
  throws, or returns `null` or an instance of the wrong type (an `InvalidFallbackInstanceException`), the target is left
  untouched and the instances already resolved through the fallback resolver are released again. A wrong instance is
  handed back through `Release` as well.
- **Deferred injection.** A pending injection counts the types the fallback resolver can resolve as resolvable.
  Registering the fallback resolver completes the pending injections that only waited for those types, and invokes their
  callbacks before `RegisterFallbackResolver` returns (or after the map registration it was called from).
- **Cycle check.** Types resolved through the fallback resolver are not followed by the cycle check.
- **Unregistering.** Disposing the handle, or `ClearRootLayer()`, releases everything resolved through the fallback
  resolver (calling `Release` for each instance), sets those fields to `null` and extinguishes their instance handles.
- **Called under the container lock.** The fallback resolver's members must not call back into the injector.
  `ForceReleased` may be raised from any thread, also from within `Release`.

### Handles and unwinding
- **Everything is a handle** (`IInjectionHandle : IDisposable`), so it works with `using`.
- **`IsExtinguished`** tells whether a handle has been disposed, using an extinguished handle throws an
  `ExtinguishedHandleException`.
- **Releasing a handle cleans up after itself.** Injected fields are set back to `null`, transient instances are
  disposed and pooled instances go back to their pool.
- **Disposing a map or layer** releases every handle that depends on it.
- **An injection ends with the last map it depends on.** Releasing a map clears the fields it injected. Once released
  maps have cleared every `[Inject]` field of a target, its injection handle (also a completed deferred one) is
  extinguished and the target can be injected again. A target with a field from a map that is still registered keeps
  its handle, with only the released map's fields set to `null`.
- **The binding owns what it keeps.** Singletons, cached instances and idle pooled instances are disposed by their
  binding when the map is released (or, for a cached instance, its layer), exactly once, however many handles were
  open. Releasing a handle only disposes what that handle owns: its transient instance, or a pooled instance that no
  longer fits in the pool. An instance bound with `Bind(instance)` is not created by the container and is never disposed by it.
- **Releasing a map disposes its bindings first.** They are disposed in reverse order of binding, so a singleton still
  has its `[Inject]` fields, including the ones from its own map, in its `Dispose`. The remaining handles and injected
  fields of the map are released after that. When a `Dispose` throws, the rest of the map is still released and the map
  handle is extinguished; one failure is rethrown as is, several together in an `AggregateException`.

### Errors
Each failure has its own exception, documented on the method that throws it: `ResolveFailedException`,
`InjectionFailedException`, `CyclicDependencyException`, `AlreadyInjectedException`, `InvalidBindingException`, `InvalidInjectionTargetException`,
`InvalidArgumentTypeException`, `InvalidFallbackInstanceException` and `ExtinguishedHandleException`.

## Analyzer features

`BetterInjectionSystem.Analyzers` is a Roslyn analyzer that is shipped with the library. It reports mistakes in the
editor and at build time, and removes compiler warnings that do not apply to injected fields. The
[analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Documentation~/Analyzers.md) goes through every rule in depth, with examples, the cases
each rule leaves to the runtime checks, and how to configure them.

### Rules
| Id | Severity | Reports |
|---|---|---|
| **BIS001** | Error | `As<T>()` with a type that the bound type does not inherit from or implement |
| **BIS002** | Error | `Except<T>()` with a type that the bound type does not inherit from or implement (`object` is allowed) |
| **BIS003** | Error | An assignment to an `[Inject]` field, including an initializer such as `= null!`. Only the injector may set it, a value set in code would be overwritten or hide a missing binding |
| **BIS004** | Warning | A handle returned by `ResolveHandle<T>()` that is discarded, so it can never be disposed |
| **BIS005** | Info | A handle stored in a local that is never disposed nor handed off (returned, stored, passed on or captured) |
| **BIS006** | Warning | A map handle returned by `RegisterMap()` that is discarded, so the map can only be removed with its whole layer |
| **BIS007** | Info | A map handle stored in a local that is never disposed nor handed off |
| **BIS008** | Warning | An injection handle returned by `Inject()` or `DeferInjection()` that is discarded, so the injection can never be released (or cancelled while pending) |
| **BIS009** | Info | An injection handle stored in a local that is never disposed nor handed off |
| **BIS010** | Error | `Inject()` on an object that can never have `[Inject]` fields: it is created in the call, its type is `sealed`, or its type is `private` or `internal` and no derived type in the assembly declares any |
| **BIS011** | Info | `Inject()` on a base type without `[Inject]` fields. Fine when the object is a derived type that has them (the message lists the ones found), otherwise injection throws |
| **BIS012** | Warning | An `[Inject]` field that is not `readonly`. The injector can set readonly fields, so marking them lets the compiler reject any other write |
| **BIS013** | Warning | A fallback resolver handle returned by `RegisterFallbackResolver()` that is discarded, so the fallback resolver can only be unregistered by clearing the root layer |
| **BIS014** | Info | A fallback resolver handle stored in a local that is never disposed nor handed off |

BIS010 and BIS011 only look at the type known at the call site, `object`, interfaces and generic type parameters are left to
the runtime check. Types from other assemblies that use the injector are skipped too, the compiler does not load their
private fields, so their `[Inject]` fields can't be seen. The runtime check stays in place for everything the analyzer
doesn't cover or that is suppressed.

### Suppressions
| Id | Suppresses | Why |
|---|---|---|
| **BISS001** | CS0649, field is never assigned | `[Inject]` fields are assigned by the injector |
| **BISS002** | CS8618, non-nullable field is uninitialized | The injector sets the field, so no `= null!` is needed (which BIS003 would report anyway) |

The rules are configured like any other analyzer, e.g. `dotnet_diagnostic.BIS005.severity = warning` in `.editorconfig`.

## Unity

To generate the Unity-compatible version of the library (stripping JetBrains annotations, adding `Preserve` attributes
and emitting assembly definition metadata):
1. Open the solution in **JetBrains Rider**.
2. Select the **Generate Unity Variant** run configuration and click **Run**.
3. The library, tests, samples and editor tooling are exported into the `UnityValidation` project
   (`Assets/BetterInjectionSystem`, `Assets/Tests`, `Assets/Samples` and `Assets/BetterInjectionSystem.Editor`).

`BetterInjectionSystem.Samples.Unity` and `BetterInjectionSystem.Editor.Unity` compile against the Unity editor installed
through Unity Hub (see `Unity.props`): every UnityEngine module, UI Toolkit included, and for the editor project every
UnityEditor module as well. The editor project only runs inside the Unity editor and can see the internals of the library.

### Unity package
The library, its analyzer, the editor tooling and the samples are also published as a standalone Unity (UPM) package
`com.nolimet.betterinjectionsystem`, signed for its Unity organization. It's published on
[OpenUPM](https://openupm.com/packages/com.nolimet.betterinjectionsystem/) from the public repository
[Better-Injection-System-UPM](https://github.com/nolimet/Better-Injection-System-UPM), which holds nothing but the
package and mirrors the `upm` branch of the source repository.

**Installing from OpenUPM** (recommended): with the [openupm-cli](https://openupm.com/docs/getting-started-cli.html),
run `openupm add com.nolimet.betterinjectionsystem` in the project folder. Or add the scoped registry to
`Packages/manifest.json` yourself:
```json
"scopedRegistries": [
  {
    "name": "package.openupm.com",
    "url": "https://package.openupm.com",
    "scopes": ["com.nolimet.betterinjectionsystem"]
  }
],
"dependencies": {
  "com.nolimet.betterinjectionsystem": "1.2.0"
}
```
The package is signed (`upm pack` with the organization's service account), so Unity 6.3 and later show it as signed
and verify that it wasn't changed after it was packed.

**Installing from git**: in Unity open **Window > Package Manager**, click **+ > Install package from git URL...** and enter
`https://github.com/nolimet/Better-Injection-System-UPM.git` for the latest version, or
`https://github.com/nolimet/Better-Injection-System-UPM.git#v1.2.0` for a specific one. You can also add it to
`Packages/manifest.json` directly:
```json
"com.nolimet.betterinjectionsystem": "https://github.com/nolimet/Better-Injection-System-UPM.git#v1.2.0"
```
Unity locks a branch to the commit it installed, so the URL without a version only updates when you install it again.
A package installed from git isn't signed, only the tarball is. The signed `.tgz` is attached to every
[release of the public repository](https://github.com/nolimet/Better-Injection-System-UPM/releases), and
**+ > Install package from tarball...** installs it.

**What's inside** (the layout Unity documents for packages):
- **`Runtime/`**: the library as the assembly definition `BetterInjectionSystem`. Reference it from your own assembly
  definitions; code in `Assembly-CSharp` gets it automatically. The analyzer DLL sits next to it, so the
  [analyzer rules](#analyzer-features) run for every assembly that references the library. Its source and a project to
  rebuild it are in `Runtime/Analyzers~`.
- **`Editor/`**: the [Inspector window](#inspector-window) (`BetterInjectionSystem.Editor`), with the test data its
  **Create Test Data** button builds in `Editor/TestSetup` (`BetterInjectionSystem.TestSetup`, Editor only and not
  referenced by your assemblies).
- **Samples**: every [sample](#samples) is listed on the package's **Samples** tab in the Package Manager, named
  and described as in the list below, with its own **Import** button. Importing copies it to
  `Assets/Samples/Better Injection System/<version>/<NN Name>`. Each sample compiles into its own assembly definition
  (`BetterInjectionSystem.Samples.HelloInjection`, ...), and the samples that use the shared types of `00_Shared` get
  their own copy in their folder, so any sample can be imported, and deleted, on its own.
- **Documentation**: the Package Manager's **Documentation** link opens this README at the version's release tag.
  **Changelog** opens the version's release notes. `README.md` and `Documentation~/` (this README, the
  [analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Documentation~/Analyzers.md) and the [explainers](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Documentation~/README.md)) are in
  the package for offline reading, with their relative links turned into links to GitHub (the explainers keep their
  links to each other). The [license](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/LICENSE.md) is shipped as `LICENSE.md`, and the
  **Licenses** link opens it on GitHub. The export warns when the repository root has no `LICENSE`, `LICENSE.md` or
  `LICENSE.txt`, and then leaves the license out.
- The tests are not part of the package. They run in the [validation project](#unity-validation-project).

Every file and folder gets a `.meta` file with a GUID derived from its path. Unity can't create `.meta` files in a
package installed from git and ignores assets without one. The derived GUIDs stay the same from version to version,
so references to the package's assets keep working after an update.

**Building it**: the [Unity package workflow](#continuous-integration) deploys it. To build it locally, run
```
dotnet run --project UnityExporter -- --package <directory> [--version 1.2.0] [--source-ref v1.2.0] [--public-repository <url>]
```
- `--version` sets the package version (`<major>.<minor>.<patch>[-prerelease]`, default `0.0.0-local`).
- `--source-ref` sets the git tag, branch or commit that the documentation links point to (default `master`).
- `--public-repository` points the links at the public mirror instead (its `v<version>` tag): `package.json`'s
  documentation, changelog and license URLs and every link to a file the package ships a copy of (the README, the
  license, the analyzer README, the explainers, the sample READMEs). A link to a file the package doesn't ship becomes
  plain text, since this repository is private.
- The directory must be empty or hold an earlier export of the package. Everything in it except `.git` is replaced.
- The hand-written fields of `package.json` (name, display name, description, minimum Unity version, license, author,
  dependencies) are in `UnityExporter/Package/package.json`. The exporter adds
  the version, the documentation and changelog links and the samples.
- The export fails when a sample folder is missing from the README's sample list, or the list names a folder that
  doesn't exist. It also fails, like the validation export, on code Unity can't compile.

### Inspector window
**Window > Better Injection System > Inspector** shows the live state of the container as a graph: the layer tree, the
maps on each layer and their bindings.

### Samples
`BetterInjectionSystem.Samples.Unity` contains small, self contained examples. Each folder has a README with how to set
the sample up in a scene, the expected console output and a walkthrough of the code. Each sample is meant to be run on
its own in an empty scene.
1. [**Hello Injection**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/01_Hello_Injection/README.md): a first map and injecting a `MonoBehaviour`.
2. [**Alias Injection**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/02_Alias_Injection/README.md): one instance injected as its own type, its base class and its interface with `AsAll()`.
3. [**Resolver**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/03_Resolver/README.md): resolving a single value with `ResolveHandle`.
4. [**Factory Usage**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/04_Factory_Usage/README.md): factory bindings and transient instances.
5. [**Lifetimes**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/05_Lifetimes/README.md): singleton, transient and cached compared, resolved from a layer and from its child layer.
6. [**Pooling**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/06_Pooling/README.md): renting instances from a pool with `AsPooled(...).NonLazy()` and returning them by disposing the handle.
7. [**Transient Disposal**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/07_Transient_Disposal/README.md): an `IDisposable` transient is disposed when its handle or injection is released.
8. [**Child Layers**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/08_Child_Layers/README.md): a child layer overrides a binding of its parent and still shares the parent's other bindings.
9. [**Scene Layer**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/09_Scene_Layer/README.md): a `MonoBehaviour` installer that creates a named layer per scene and removes it when the scene unloads.
10. [**Layer Teardown**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/10_Layer_Teardown/README.md): disposing a layer unwinds its maps, resolved values and injected fields.
11. [**Scene References**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/11_Scene_References/README.md): binding scene objects and `ScriptableObject`s from the inspector with `Bind(instance)`.
12. [**Composing Maps**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/12_Composing_Maps/README.md): `AsAll().Except<T>()`, `UnBind<T>()` in a derived map and a map that registers another map.
13. [**All Or Nothing**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/13_All_Or_Nothing/README.md): a failed injection leaves every field untouched.
14. [**Cyclic Dependency**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/14_Cyclic_Dependency/README.md): a target whose `[Inject]` fields lead back to itself is rejected.
15. [**Putting It Together**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/15_Putting_It_Together/README.md): an application layer, a level layer and a pooled enemy spawner in one scene.
16. [**Deferred Injection**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/16_Deferred_Injection/README.md): an object injected once its map is registered later, a cancelled and a failed deferred injection.
17. [**Fallback Resolver**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/Samples~/17_Fallback_Resolver/README.md): an old service locator plugged in as fallback resolver while migrating its services to maps.

### Unity validation project
A lightweight Unity project in `UnityValidation/` for testing the Unity lifecycle, the test runner and the integration:
- **Attach in Rider**: right-click the solution, **Attach Existing Project...** and select `UnityValidation/UnityValidation.sln`
  or the `UnityValidation` directory.
- **Run tests**: use the Unity Test Runner, or batchmode from the CLI, to run the tests in `UnityValidation/Assets/Tests`.

## Tests

`Unit-Tests` (NUnit) covers the library and the analyzer, run them with `dotnet test Unit-Tests`.

## Benchmarks

Performance is measured with BenchmarkDotNet in `Benchmark-tests`. See its README for how
to run them and what they measure.

## Public API

Every public member of the library is listed in `BetterInjectionSystem/PublicAPI.Shipped.txt` (released) and
`BetterInjectionSystem/PublicAPI.Unshipped.txt` (added since the last release), checked by
`Microsoft.CodeAnalysis.PublicApiAnalyzers`. Adding public API without listing it (RS0016) or removing listed API
(RS0017) is a warning locally and a build error on CI, so every API change shows up in the diff. Use the
"Add to public API" quick fix to update the file. When releasing, move the entries from `Unshipped` to `Shipped`.

## Continuous integration

GitHub Actions (`.github/workflows`) runs on GitHub-hosted runners. Every check is a job of one workflow, so a push or
pull request shows a single run:

- **CI** (`ci.yml`): runs on each push to and pull request against `master`, in stages so a broken build stops early:
  ```
  Stage 1   Compile (.NET 10, .NET 11)                       Docs links
  Stage 2   Unit tests (.NET 9, .NET 10 + coverage, .NET 11)     (independent, runs alongside)
            Unity export up to date
  ```
  - **Compile** builds the library itself for `net10.0` and `net11.0` instead of `netstandard2.1`
    (`-p:CompatTargetFramework=net10.0`), as Unity 7 compiles the sources against a modern .NET base library. A
    library type whose name clashes with a type that only exists there (such as
    `System.Collections.Generic.ReferenceEqualityComparer`) is an ambiguous reference in that build, so it fails here
    rather than in Unity. It's the fastest check, and the stage 2 jobs only start once it passed.
  - **Unit tests** run `Unit-Tests` on `net9.0`, `net10.0` and `net11.0`, with the `.trx` results as artifacts. The
    `net10.0` run also measures line and branch coverage per project (`BetterInjectionSystem`,
    `BetterInjectionSystem.Analyzers`) and shows it on the run's summary page, with the HTML report as an artifact.
    Coverage is a statistic, it never fails the build.
  - **Unity export up to date** runs `UnityExporter` and fails when the result differs from the checked-in
    `UnityValidation/Assets`, so a change can't be merged without regenerating the export. No Unity editor is needed.
    Line endings are ignored, and for the rebuilt analyzer DLLs, whose bytes differ on every build, only added or
    removed files count. It also exports the [Unity package](#unity-package), so a change that breaks the package fails
    here and not when deploying.
  - **Docs links** checks every relative link, `#anchor` and external URL in the Markdown files (not the generated
    copies in `UnityValidation`). It depends on external sites, so it doesn't hold up the other jobs, but it fails the
    run like any other check. It also runs on its own every Monday, as external pages can disappear. Rate limited (429)
    and temporarily unavailable (503) responses count as fine, since github.com sends 503 to Actions runners for pages
    that exist. The package's OpenUPM page is skipped until OpenUPM lists the package.

  Releases call the same workflow (`workflow_call`) and only go ahead when every job passes on the commit being
  released. A new check belongs in `ci.yml` as another job.
- **Release** (`release.yml`): pushing a tag `v<major>.<minor>.<patch>` (or `v1.2.0-preview.1` for a prerelease)
  first runs CI on the tagged commit. Only when every job passes does it pack the NuGet package (the library with the analyzer bundled, version taken from the tag), zips the
  Unity export (library, editor tooling and samples with their `.meta` files) and creates a GitHub release with both
  attached and notes generated since the previous `v*` tag. The package is pushed to nuget.org only when the `NUGET_API_KEY` repository secret
  is set. Once the release succeeded, it runs the Unity package workflow.
- **Unity package** (`unity-package.yml`): called by the release once it succeeded, or started by hand with a version.
  A manual run first runs CI on that commit itself, and nothing happens unless every job passes. It
  exports the
  [Unity package](#unity-package) into a worktree of the `upm` branch, with its documentation links pointing at the
  public mirror (`--public-repository`). It replaces the previous version there, commits, tags the commit
  `upm/v<version>` and pushes both (the first run creates the branch), and uploads the unsigned package as a `.tgz`
  artifact. It fails when the `upm/v<version>` tag already exists. It then starts the **Sign and publish** workflow of
  the public repository [Better-Injection-System-UPM](https://github.com/nolimet/Better-Injection-System-UPM)
  (`workflow_dispatch`, with the tag and the version), using the secret `UPM_MIRROR_TOKEN`: a fine-grained token for
  that repository with only "Actions: read and write". It can start the public repository's workflows, but can't change
  its files, tags or releases; everything there is written by the public repository's own workflow. A manual run with
  **dry run** only exports and uploads the artifact.
- **Sign and publish** (`publish.yml` in the public repository): started that way, pulls the `upm/v<version>` tag (with
  the secret `SOURCE_REPOSITORY_TOKEN`, a fine-grained token for this repository with "Contents: read-only"), packs and
  signs it with Unity's UPM CLI (`upm pack --organization-id`, secrets `UPM_SERVICE_ACCOUNT_KEY_ID`,
  `UPM_SERVICE_ACCOUNT_KEY_SECRET` and `UPM_ORG_ID`) and checks that the tarball holds the signature
  (`.attestation.p7m`) and the right name and version. It then replaces its default branch with the package, tags the
  commit `v<version>` and creates a release with the signed tarball attached. The release is created as a draft and
  published once the tarball is attached, with the secret `RELEASE_TOKEN` (a fine-grained token for the public
  repository with "Contents: read and write"): a release published with a workflow's own token doesn't start other
  workflows.
- **Publish on OpenUPM** (`openupm.yml` in the public repository): on that published release, triggers OpenUPM with
  [`openupm/openupm-action`](https://github.com/openupm/openupm-action) and waits until the version is published.
  OpenUPM only accepts this trigger from a tag push or a published release, not from the `workflow_dispatch` that
  starts the sign and publish workflow, hence the separate workflow.
  OpenUPM tracks the public repository with the metadata in
  `UnityExporter/Package/openupm.yml` (`trackingMode: githubRelease`), so it
  publishes the signed release asset unchanged, and also finds releases on its own, only later. The sign and publish
  workflow run by hand signs any branch or tag of the `upm` branch as a dry run, keeping the tarball as an artifact.

## License

BetterInjectionSystem is released under the [MIT License](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.2.1/LICENSE.md).
