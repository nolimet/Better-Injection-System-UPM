# BetterInjectionSystem

A dependency injection system for .NET applications and Unity. It is built around **layers** that can be torn down as a
whole: dispose a layer, or clear the root layer, and everything that was registered, resolved and injected through it is
unwound again.

The system is deliberately strict. If a single `[Inject]` field of an object cannot be resolved, the whole injection is
rejected before a single field is set. Mistakes surface immediately instead of as a `null`
somewhere later, and a Roslyn analyzer catches a part of them before the code even runs.

**Using an AI coding agent?** Point it at [`AGENTS.md`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/AGENTS.md): instructions written for agents,
shipped at the root of the Unity package, with a set of [agent skills](#agent-instructions-and-skills) to install into
your project.

## Requirements

**Using the library**

- A runtime that supports **.NET Standard 2.1**: .NET Core 3.0+ / .NET 5+, Mono 6.4+ or Unity 2021.2+.
- For Unity, the Unity package (see [Unity package](#unity-package)), which needs Unity **6000.0** or newer. It is
  validated against Unity **6000.6**.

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

**How it works**: the [explainers in `Documentation/`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/README.md) go through the mental model behind the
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
- **Named layers.** Pass a name to `AddLayer` and look it up later with `GetLayer(name)` or
  `TryGetLayer(name, out layer)`.
- **Tear-down.** Disposing a layer disposes its children, its maps and everything injected through it.
  `InjectionLayerManager.ClearRootLayer()` resets the whole system, including unregistering the
  [fallback resolver](#fallback-resolver).

### Maps

- **Bindings are grouped in maps** (`IInjectionMap`). `Construct` binds the types, `Deconstruct` is called when the map
  is removed.
- **Validated on registration.** A map without bindings, or with a binding without a lifetime, is rejected and its
  `Deconstruct` is called, so a half registered map never stays behind.
- **Nested maps.** A map may register other maps from its `Construct`.
- **One registration per map instance.** Registering a map instance that is still registered (on any layer), or
  registering it again from its own `Construct`, throws a `MapAlreadyRegisteredException` before `Construct` runs and
  leaves the earlier registration alone. Dispose its handle first, or register a new instance. Another instance of the
  same map type on the same layer is registered, but logs a warning: its bindings replace the earlier map's.
- **Binding a type twice on one layer logs a warning.** When a map binds a type that a map on the same layer, or an
  earlier binding in the same map, already binds, the binding registered last wins (also after the layer rebuilds its
  table because another map was added or removed), and one warning per registration lists each such type and the map
  that bound it before. A type both bindings only reach as an alias from the .NET SDK or Unity (`EventArgs`,
  `MonoBehaviour`, `Component`...) is left out of it. Overriding a parent layer's binding from a child layer logs
  nothing, that is what child layers are for.
- **`UnBind<T>()`** removes a binding again from within a map.

### Bindings

| Binding                  | Description                                       |
|--------------------------|---------------------------------------------------|
| `Bind<T>()`              | Creates `T` with its parameterless constructor    |
| `Bind(() => new T(...))` | Creates `T` with a factory method                 |
| `Bind(instance)`         | Binds an existing instance, always as a singleton |

### Lifetimes

| Lifetime                            | Behaviour                                                                                                                  |
|-------------------------------------|----------------------------------------------------------------------------------------------------------------------------|
| `AsSingleton()`                     | One shared instance, disposed (`IDisposable`) once when its map is released, never when a handle or injection is released  |
| `AsTransient()`                     | A new instance on every resolve, disposed (`IDisposable`) when its handle is released                                      |
| `AsCached()`                        | One instance per layer, disposed when that layer or the map is released                                                    |
| `AsPooled(maxPoolSize, poolWarmup)` | Instances are rented from a pool and returned when their handle is released                                                |
| `.NonLazy()`                        | After `AsSingleton()` or `AsPooled()`: create the singleton or warm up the pool while registering, instead of on first use |

### Aliases

- **`As<TInterface>()`** makes a binding resolvable as its base classes or interfaces (up to four type arguments, or
  `As(params Type[])`). The bound type itself always stays resolvable.
- **`AsAll()`** registers every base class and interface of the type at once, **`Except<T>()`** leaves specific ones out
  again.
- **`AsAll()` leaves out .NET SDK interfaces.** Interfaces defined in a `System`, `System.*`, `Microsoft.*`, `mscorlib`
  or `netstandard` assembly (`IDisposable`, `IEquatable<T>`, `IEnumerable<T>`...) are not added: they describe what a
  type can do, not a service to resolve. Your own interfaces that extend them are added, and so are base classes from
  the .NET SDK. Add one explicitly with `As<IDisposable>()` when you do want it; `Except<IDisposable>()` after
  `AsAll()` changes nothing.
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
  `CyclicDependencyException`, before anything is injected. A field declared as an interface or abstract class is
  followed
  to the type the layer binds to it, so a cycle that only exists through the bindings is found too, and the same target
  can be cyclic on one layer and fine on another that binds a different implementation.
- **Reflection cache.** The injectable fields and the cycle check of a type are computed once and reused for every later
  injection of that type, which makes injection 4.5 to 14 times faster (see
  the benchmarks).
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
- **Otherwise pending.** Nothing is set on the target until every field can be resolved. Each map registered on the
  layer
  or one of its parents checks the pending injection again, and the one that completes it injects the target.
- **The callback runs after the registration.** It is invoked once the map registration has finished, outside the
  container lock and on the thread that registered the map, so it may register maps, inject or dispose handles itself.
- **Failures don't escape the map registration.** When completing the injection fails, for instance because a factory
  throws, the target is left untouched, the handle is extinguished and `onFailed` is invoked instead of `callback`. A
  failed injection is not retried. Without `onFailed`, when it throws, or when `callback` itself throws, the exception
  is
  logged (`Debug.LogException` in Unity, the console in .NET).
- **Only missing bindings are deferred.** An invalid target or a cyclic dependency still throws from `DeferInjection`.
  A cycle through an interface or abstract field that isn't bound yet can't be seen then, it fails the injection once
  the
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
    public IReadOnlyList<Type> LegacyInjectAttributes { get; } = new[] { typeof(OldSystem.InjectAttribute) };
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
- **Warnings.** One warning per registration is logged (`Debug.LogWarning` in Unity, the console in .NET) the first
  time anything goes through the fallback resolver: a type resolved through it, or a field injected because of one of
  its legacy inject attributes. It names that first type or field and points to the
  [Inspector window](#inspector-window)'s *Fallback resolver* tab, which lists everything that still has to be
  migrated; in the Unity editor the menu path in the message is a link that opens the window on that tab. Nothing else
  that goes through it is logged, so a project with many legacy types doesn't flood the console. Separately, a warning
  is logged once per type the first time a layer binding of a type is skipped because it was resolved through the
  fallback resolver before. Re-registering a fallback resolver starts over.
- **The fallback resolver owns its instances.** The injector doesn't cache, create or dispose them, `CanResolve` is
  asked on every resolve. `Release(type, instance)` is called exactly once for every successful `Resolve`, when the
  field or instance handle holding it is released, so a reference count in the fallback resolver stays correct.
  `ResolveHandle` is lazy like any handle: `Resolve` is only called by `GetInstance`, and a handle that never got its
  instance releases nothing.
- **Released by the fallback resolver.** Raising `ForceReleased(instance)` makes the injector let go of the instance
  like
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
- **Legacy inject attributes.** While the fallback resolver is registered, fields marked with one of its
  `LegacyInjectAttributes` (the old system's own inject attribute) are injected as if they were marked `[Inject]`:
  bindings first, then the fallback resolver, all or nothing with the other fields, followed by the cycle check. Only
  fields count, the attribute's own settings are ignored. The list is read once by `RegisterFallbackResolver` (return
  an empty list when there are none), which throws an `ArgumentException` when it is `null` or contains `null` or a
  non-attribute type. The first such field counts as using the fallback resolver for its one warning (see
  *Warnings*). Once the fallback
  resolver is unregistered they no longer count: a target with only such fields throws an
  `InvalidInjectionTargetException`, fields already injected from a binding keep their value, and pending deferred
  injections stop waiting for them (completing, or failing when no field is left). The analyzer can't see which
  fallback resolver is registered at runtime: list the same attributes in its `bis.legacy_inject_attributes` option
  so it treats those fields like `[Inject]` fields (see [Legacy inject attributes](#legacy-inject-attributes)).
  Without it they get the compiler's "never assigned" warning.
- **Unregistering.** Disposing the handle, or `ClearRootLayer()`, releases everything resolved through the fallback
  resolver (calling `Release` for each instance), sets those fields to `null` and extinguishes their instance handles.
- **Called under the container lock.** The fallback resolver's members must not call back into the injector.
  `ForceReleased` may be raised from any thread, also from within `Release`.
- **Migrating.** The [Inspector window](#inspector-window)'s *Fallback resolver* tab lists every type that went through
  the fallback resolver, the layers it was resolved on, what it supplied, and whether a layer binds the type yet, and
  every field injected because of a legacy inject attribute.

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
  longer fits in the pool. An instance bound with `Bind(instance)` is not created by the container and is never disposed
  by it.
- **Releasing a map disposes its bindings first.** They are disposed in reverse order of binding, so a singleton still
  has its `[Inject]` fields, including the ones from its own map, in its `Dispose`. The remaining handles and injected
  fields of the map are released after that. When a `Dispose` throws, the rest of the map is still released and the map
  handle is extinguished; one failure is rethrown as is, several together in an `AggregateException`.

### Errors

Each failure has its own exception, documented on the method that throws it: `ResolveFailedException`,
`InjectionFailedException`, `CyclicDependencyException`, `AlreadyInjectedException`, `InvalidBindingException`,
`InvalidInjectionTargetException`,
`InvalidArgumentTypeException`, `InvalidFallbackInstanceException`, `MapAlreadyRegisteredException` and
`ExtinguishedHandleException`.

## Analyzer features

`BetterInjectionSystem.Analyzers` is a Roslyn analyzer that is shipped with the library. It reports mistakes in the
editor and at build time, and removes compiler warnings that do not apply to injected fields. The
[analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md) goes through every rule in depth, with examples, the cases
each rule leaves to the runtime checks, and how to configure them.

### Rules

| Id         | Severity | Reports                                                                                                                                                                                                 |
|------------|----------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **BIS001** | Error    | `As<T>()` with a type that the bound type does not inherit from or implement                                                                                                                            |
| **BIS002** | Error    | `Except<T>()` with a type that the bound type does not inherit from or implement (`object` is allowed)                                                                                                  |
| **BIS003** | Error    | An assignment to an `[Inject]` field, including an initializer such as `= null!`. Only the injector may set it, a value set in code would be overwritten or hide a missing binding                      |
| **BIS004** | Warning  | A handle returned by `ResolveHandle<T>()` that is discarded, so it can never be disposed                                                                                                                |
| **BIS005** | Info     | A handle stored in a local that is never disposed nor handed off (returned, stored, passed on or captured)                                                                                              |
| **BIS006** | Warning  | A map handle returned by `RegisterMap()` that is discarded, so the map can only be removed with its whole layer                                                                                         |
| **BIS007** | Info     | A map handle stored in a local that is never disposed nor handed off                                                                                                                                    |
| **BIS008** | Warning  | An injection handle returned by `Inject()` or `DeferInjection()` that is discarded, so the injection can never be released (or cancelled while pending)                                                 |
| **BIS009** | Info     | An injection handle stored in a local that is never disposed nor handed off                                                                                                                             |
| **BIS010** | Error    | `Inject()` on an object that can never have `[Inject]` fields: it is created in the call, its type is `sealed`, or its type is `private` or `internal` and no derived type in the assembly declares any |
| **BIS011** | Info     | `Inject()` on a base type without `[Inject]` fields. Fine when the object is a derived type that has them (the message lists the ones found), otherwise injection throws                                |
| **BIS012** | Warning  | An `[Inject]` field that is not `readonly`. The injector can set readonly fields, so marking them lets the compiler reject any other write                                                              |
| **BIS013** | Warning  | A fallback resolver handle returned by `RegisterFallbackResolver()` that is discarded, so the fallback resolver can only be unregistered by clearing the root layer                                     |
| **BIS014** | Info     | A fallback resolver handle stored in a local that is never disposed nor handed off                                                                                                                      |

BIS010 and BIS011 only look at the type known at the call site, `object`, interfaces and generic type parameters are
left to
the runtime check. Types from other assemblies that use the injector are skipped too, the compiler does not load their
private fields, so their `[Inject]` fields can't be seen. The runtime check stays in place for everything the analyzer
doesn't cover or that is suppressed.

### Suppressions

| Id          | Suppresses                                  | Why                                                                                       |
|-------------|---------------------------------------------|-------------------------------------------------------------------------------------------|
| **BISS001** | CS0649, field is never assigned             | `[Inject]` fields are assigned by the injector                                            |
| **BISS002** | CS8618, non-nullable field is uninitialized | The injector sets the field, so no `= null!` is needed (which BIS003 would report anyway) |

The rules are configured like any other analyzer, e.g. `dotnet_diagnostic.BIS005.severity = warning` in `.editorconfig`.

### Legacy inject attributes

The analyzer only knows `[Inject]` until it is told which legacy inject attributes the
[fallback resolver](#fallback-resolver) lists in `LegacyInjectAttributes`, since that is only known at runtime. List
them in an `.editorconfig` (or a `.globalconfig`):

```ini
[*.cs]
bis.legacy_inject_attributes = Zenject.InjectAttribute, OldSystem.InjectAttribute
# Optional, off by default: also check these fields with BIS003 and BIS012
bis.legacy_inject_attributes_apply_rules = true
```

- **Treated like `[Inject]` fields.** BISS001 and BISS002 suppress the compiler warnings on fields marked with a listed
  attribute (or one derived from it, as at runtime), and BIS010/BIS011 count them as injected fields.
- **Rules are opt-in.** BIS003 and BIS012 only check them with `bis.legacy_inject_attributes_apply_rules = true`, so
  code still written for the old system keeps building mid-migration. Their messages name the attribute
  (`'_score' is an [OldInject] field, make it readonly`).
- **Full metadata names**, separated by commas or semicolons, nested types with `+` (`OldSystem.Container+InjectAttribute`).
  A name the compilation can't find (a typo, an unreferenced or ambiguous type) is ignored without a warning.
- **Keep it in sync by hand.** The analyzer can't compare the option with `LegacyInjectAttributes`; an attribute
  listed only in the option silences the warnings on fields the injector never sets.
- **Unity** doesn't read `.editorconfig`: put the options with `is_global = true` in `Assets/Default.globalconfig`,
  or in a `.globalconfig` next to an assembly definition, which replaces `Default.globalconfig` for that assembly.
  [Sample 17](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/17_Fallback_Resolver/README.md) ships one.

The [analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md#legacy-inject-attributes) has the details.

## Unity

### Unity package

The library, its analyzer, the editor tooling and the samples are also published as a standalone Unity (UPM) package
`com.nolimet.betterinjectionsystem`, signed for its Unity organization. It's published on
OpenUPM from the public repository
[Better-Injection-System-UPM](https://github.com/nolimet/Better-Injection-System-UPM).

**Installing from OpenUPM** (recommended): with the `openupm-cli`,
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

**Installing from git**: in Unity open **Window > Package Manager**, click **+ > Install package from git URL...** and
enter
`https://github.com/nolimet/Better-Injection-System-UPM.git` for the latest version, or
`https://github.com/nolimet/Better-Injection-System-UPM.git#v1.2.0` for a specific one. You can also add it to
`Packages/manifest.json` directly:

```json
"com.nolimet.betterinjectionsystem": "https://github.com/nolimet/Better-Injection-System-UPM.git#v1.2.0"
```

Unity locks a branch to the commit it installed, so the URL without a version only updates when you install it again.
A package installed from git isn't signed, only the tarball is. The signed `.tgz` is attached to every
[release of the public repository](https://github.com/nolimet/Better-Injection-System-UPM/releases), and **+ > Install
package from tarball...** installs it.

**What's inside** (the layout Unity documents for packages):

- **`Runtime/`**: the library as the assembly definition `BetterInjectionSystem`. Reference it from your own assembly
  definitions; code in `Assembly-CSharp` gets it automatically. The analyzer DLL sits next to it, so the
  [analyzer rules](#analyzer-features) run for every assembly that references the library. Its source and a project to
  rebuild it are in `Runtime/Analyzers~`.
- **`Editor/`**: the [Inspector window](#inspector-window) (`BetterInjectionSystem.Editor`) and the
  [agent skill installer](#agent-instructions-and-skills).
- **`AGENTS.md`** and **`Skills~/`**: the [instructions and skills for AI agents](#agent-instructions-and-skills).
- **Samples**: every [sample](#samples) is listed on the package's **Samples** tab in the Package Manager, named
  and described as in the list below, with its own **Import** button. Importing copies it to
  `Assets/Samples/Better Injection System/<version>/<NN Name>`. Each sample compiles into its own assembly definition
  (`BetterInjectionSystem.Samples.HelloInjection`, ...), and the samples that use the shared types of `00_Shared` get
  their own copy in their folder, so any sample can be imported, and deleted, on its own.
- **Documentation**: the Package Manager's **Documentation** link opens this README at the version's release tag.
  The same documentation is on the [wiki](https://github.com/nolimet/Better-Injection-System-UPM/wiki) of the public
  repository, one page per file, updated with every release. **Changelog** opens the version's release notes.
  `README.md` and `Documentation~/` (this README, the
  [analyzer README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/Analyzers.md) and the [explainers](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Documentation~/README.md)) are in
  the package for offline reading, with their relative links turned into links to GitHub (the explainers keep their
  links to each other). The [license](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/LICENSE.md) is shipped as `LICENSE.md`, and the **Licenses** link opens it on
  GitHub.

Every file and folder gets a `.meta` file with a GUID derived from its path. Unity can't create `.meta` files in a
package installed from git and ignores assets without one. The derived GUIDs stay the same from version to version,
so references to the package's assets keep working after an update.

### Inspector window

**Window > Better Injection System > Inspector** shows the state of the injection system without changing it. It works
from snapshots: a copy taken under the container lock that never creates the root layer, an instance or a handle, never
calls the fallback resolver, and holds injected objects and instances only weakly, so the window keeps nothing alive.
It has three tabs:

- **Layers**: the layer tree. Selecting a layer shows its path to the root, its maps with their bindings (lifetime,
  aliases, and what each binding holds: whether its singleton was created, the layers a cached binding has an instance
  for, the idle instances of a pool), the types it **overrides** from an ancestor, every type it resolves with the
  layer that binding is inherited from, its waiting deferred injections with the types they still miss, and the
  objects injected on it.
- **Injections**: every injected object, grouped by type. Selecting one shows each `[Inject]` field: the binding that
  supplied it (and the alias it was resolved through), the map, the layer that map is **registered on** and the layer
  the injection was **requested from** (they differ when a child layer uses a parent's binding), and the instance.
  The same instance gets the same `#number` everywhere in a snapshot, so a shared singleton is recognizable. A field
  changed after the injection is flagged. *Resolves now* shows how the field's type resolves with the current
  registrations and which bindings it shadows; that is the current state, the provenance above is what was recorded
  when the field was injected. Unity objects get **Ping** and **Select** buttons. `ResolveHandle` handles are listed
  too. The toolbar's search field filters on the type of the object, of a field or of an injected instance, and every
  type name in the window is a link that searches for it.
- **Fallback resolver**: whether one is registered and its type, every type that went through it with the layers it
  was resolved on, the fields and handles it supplied and the objects it was injected into, whether a layer binds the
  type yet, and what is left to do to migrate the type away from it. It also lists its legacy inject attributes and
  every field injected because of one (still to be marked `[Inject]`); the *Injections* tab flags those fields with the
  attribute.

Long lists in the details panes (objects injected on a layer or of one type, resolved types, overrides, handles, the
objects a fallback type was injected into) show 100 rows at first; **Show 100 more** under the list adds the next 100,
**Show fewer** goes back to the first 100. A list keeps the rows it shows when a new snapshot is taken. The *Injections*
tab's tree lists the first 100 objects of a type (plus the selected one); its **+ N more** item opens that type's list,
which pages the same way.

The fallback resolver's warning links to the window: in the Unity editor, clicking
**Window/Better Injection System/Inspector** in that console message opens it on the *Fallback resolver* tab.

With **Auto refresh** on (the default) the window takes a new snapshot when something changed, checked every half
second; with it off, the toolbar says when the snapshot is out of date and **Refresh** takes a new one.

The window uses UI Toolkit controls available since Unity 6.0. Its look is set by style sheets in `Editor/UIToolkit/StyleSheets`: `bis-variables.uss` holds
the colors and sizes worth tweaking, `bis-components.uss` the shared elements and each tab has its own sheet.

The container only records what snapshots need beyond its normal state (a change counter, and the layers each type was
resolved through the fallback resolver on) in the Unity editor, Unity development builds, .NET debug builds, or when
`BIS_DIAGNOSTICS` is defined. In other builds, such as a release player or the Release NuGet package, those calls are
compiled out, so a shipped game pays nothing for the inspector. A snapshot taken there still works, but can't tell it is
out of date and lists no layers for fallback types.

### Agent instructions and skills

The README and the explainers are written for people. AI coding agents get their own files, shorter and written as
instructions, so an agent uses this system as it is instead of as the container it knows best:

- **`AGENTS.md`** at the root of the package (and of the public repository): the rules that matter, the whole API on
  one page, the Unity patterns, and where to read more. [`AGENTS.md`](https://agents.md) is the file name most coding
  agents look for. Its links to the package's documentation, samples and skills are relative, so they work in the
  installed package and on GitHub.
- **`Skills~/`**: task-focused instructions in the [Agent Skills](https://agentskills.io) format, one folder with a
  `SKILL.md` each. An agent loads a skill when its task matches the skill's description:

  | Skill                                                                                 | For                                                                                   |
  |---------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------|
  | [`bis-maps-and-bindings`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Skills~/bis-maps-and-bindings/SKILL.md)   | writing maps: bindings, lifetimes, aliases, map components, composing maps            |
  | [`bis-injecting-objects`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Skills~/bis-injecting-objects/SKILL.md)   | `[Inject]` fields, `Inject`, `ResolveHandle`, `DeferInjection`, keeping handles       |
  | [`bis-layers-and-scenes`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Skills~/bis-layers-and-scenes/SKILL.md)   | layers per scene and level, overriding bindings, teardown, resetting                  |
  | [`bis-troubleshooting`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Skills~/bis-troubleshooting/SKILL.md)       | every exception and analyzer diagnostic, with its cause and fix                       |
  | [`bis-fallback-migration`](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Skills~/bis-fallback-migration/SKILL.md) | migrating from another container or service locator with a fallback resolver           |

- **Installing the skills.** Agents never look for skills inside a package (it sits in `Library/PackageCache`, which
  git and most tools ignore), only in the project. **Window > Better Injection System > Install Agent Skills** copies
  them there: **For Claude Code** into `.claude/skills/`, **For Other Agents** into `.agents/skills/`. It asks first,
  lists the skills, and replaces each skill's folder as a whole (changes made to an installed copy are lost); other
  skills in that folder are left alone. An installed copy doesn't update with the package: install the skills again
  after an update. Each `SKILL.md` names the version it came from in its front matter (`metadata.package-version`).
  The skills link to the documentation on GitHub, since an installed copy no longer sits next to the package.

### Samples

`BetterInjectionSystem.Samples.Unity` contains small, self contained examples. Each folder has a README with how to set
the sample up in a scene, the expected console output and a walkthrough of the code. Each sample is meant to be run on
its own in an empty scene.

1. [**Hello Injection**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/01_Hello_Injection/README.md): a first map and injecting a
   `MonoBehaviour`.
2. [**Alias Injection**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/02_Alias_Injection/README.md): one instance injected as its
   own type, its base class and its interface with `AsAll()`.
3. [**Resolver**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/03_Resolver/README.md): resolving a single value with
   `ResolveHandle`.
4. [**Factory Usage**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/04_Factory_Usage/README.md): factory bindings and transient
   instances.
5. [**Lifetimes**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/05_Lifetimes/README.md): singleton, transient and cached
   compared, resolved from a layer and from its child layer.
6. [**Pooling**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/06_Pooling/README.md): renting instances from a pool with
   `AsPooled(...).NonLazy()` and returning them by disposing the handle.
7. [**Transient Disposal**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/07_Transient_Disposal/README.md): an `IDisposable`
   transient is disposed when its handle or injection is released.
8. [**Child Layers**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/08_Child_Layers/README.md): a child layer overrides a binding
   of its parent and still shares the parent's other bindings.
9. [**Scene Layer**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/09_Scene_Layer/README.md): a `MonoBehaviour` map that creates a
   named layer per scene and removes it when the scene unloads.
10. [**Layer Teardown**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/10_Layer_Teardown/README.md): disposing a layer unwinds its
    maps, resolved values and injected fields.
11. [**Scene References**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/11_Scene_References/README.md): binding scene objects and
    `ScriptableObject`s from the inspector with `Bind(instance)`.
12. [**Composing Maps**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/12_Composing_Maps/README.md): `AsAll().Except<T>()`,
    `UnBind<T>()` in a derived map and a map that registers another map.
13. [**All Or Nothing**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/13_All_Or_Nothing/README.md): a failed injection leaves
    every field untouched.
14. [**Cyclic Dependency**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/14_Cyclic_Dependency/README.md): a target whose
    `[Inject]` fields lead back to itself is rejected.
15. [**Putting It Together**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/15_Putting_It_Together/README.md): an application
    layer, a level layer and a pooled enemy spawner in one scene.
16. [**Deferred Injection**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/16_Deferred_Injection/README.md): an object injected
    once its map is registered later, a cancelled and a failed deferred injection.
17. [**Fallback Resolver**](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/Samples~/17_Fallback_Resolver/README.md): an old service locator
    plugged in as fallback resolver while migrating its services to maps, and a class still using the old inject
    attribute.

## License

BetterInjectionSystem is released under the [MIT License](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.3/LICENSE.md).
