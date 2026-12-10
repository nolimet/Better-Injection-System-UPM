# BetterInjectionSystem analyzers

A Roslyn analyzer that ships with BetterInjectionSystem. It reports mistakes in the editor and at build time that would
otherwise only show up at runtime, or not at all, and it removes compiler warnings that don't apply to injected fields.

The [main README](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.2/README.md#analyzer-features) has the short overview. This page goes through every rule: what it
reports, why, an example that triggers it with the fix, and what it deliberately leaves to the runtime checks.

- [Configuring severities](#configuring-severities)
- [Legacy inject attributes](#legacy-inject-attributes)
- Bindings: [BIS001](#bis001-as-type-not-a-base-type) · [BIS002](#bis002-except-type-not-a-base-type)
- Inject fields: [BIS003](#bis003-inject-field-is-assigned) · [BIS012](#bis012-inject-field-is-not-readonly)
- Handles: [BIS004 / BIS005](#bis004--bis005-instance-handles) · [BIS006 / BIS007](#bis006--bis007-map-handles) ·
  [BIS008 / BIS009](#bis008--bis009-injection-handles) · [BIS013 / BIS014](#bis013--bis014-fallback-resolver-handles)
- Injection targets: [BIS010 / BIS011](#bis010--bis011-injection-target-without-inject-fields)
-
Suppressions: [BISS001](#biss001-cs0649-field-is-never-assigned) · [BISS002](#biss002-cs8618-non-nullable-field-is-uninitialized)

## Configuring severities

The rules are configured like any other analyzer, in an `.editorconfig`:

```ini
[*.cs]
# Make the "stored but never disposed" rules warnings instead of info
dotnet_diagnostic.BIS005.severity = warning
dotnet_diagnostic.BIS007.severity = warning
dotnet_diagnostic.BIS009.severity = warning

# Turn a rule off
dotnet_diagnostic.BIS012.severity = none
```

A single occurrence can be silenced with `#pragma warning disable BIS004` / `#pragma warning restore BIS004`. The
suppressions (BISS001, BISS002) can't be configured per id; they only ever remove compiler warnings on `[Inject]`
fields (and on fields marked with a [legacy inject attribute](#legacy-inject-attributes)).

Unity doesn't read `.editorconfig` files. It reads `.globalconfig` files instead: `Assets/Default.globalconfig` for every
assembly, or one next to an assembly definition (any name), which replaces `Default.globalconfig` for that assembly
instead of adding to it. A global config starts with `is_global = true` and has no sections:

```ini
is_global = true
dotnet_diagnostic.BIS005.severity = warning
```

## Legacy inject attributes

A [fallback resolver](https://github.com/nolimet/Better-Injection-System-UPM/blob/v0.3.2/Documentation~/08-Fallback-Resolver.md#legacy-inject-attributes) can list the old injection
system's inject attributes in `LegacyInjectAttributes`; while it is registered, the injector sets fields marked with
them like `[Inject]` fields. The analyzer can't see which fallback resolver will be registered, so by default it only
knows `[Inject]`: a legacy field gets CS0649 ("never assigned") or CS8618, and no rule looks at it. Tell the analyzer
about the same attributes with two options:

| Option                                     | Value                                                                                                                     |
|--------------------------------------------|---------------------------------------------------------------------------------------------------------------------------|
| `bis.legacy_inject_attributes`             | Full metadata names of the attributes, separated by commas or semicolons                                                  |
| `bis.legacy_inject_attributes_apply_rules` | `true` also checks the fields with BIS003 and BIS012. Off by default (any other value), so unmigrated code keeps building |

```ini
[*.cs]
bis.legacy_inject_attributes = Zenject.InjectAttribute, OldSystem.InjectAttribute
bis.legacy_inject_attributes_apply_rules = true
```

```csharp
public class ScoreLogger
{
    [Zenject.Inject] private readonly ScoreService _score;   // OK, BISS001 removes CS0649 like on an [Inject] field
    [Zenject.Inject] private ScoreService _other;            // BIS012 with apply_rules: '_other' is an [Inject] field, make it readonly
}
```

What a listed attribute changes:

- **Suppressions (always):** BISS001 and BISS002 remove CS0649 and CS8618 on its fields, as on `[Inject]` fields.
- **BIS010 / BIS011 (always):** its instance fields count as injected fields, so injecting a target that only has
  legacy fields is not reported. Types from other assemblies that reference the attribute's assembly are skipped, like
  those that reference BetterInjectionSystem.
- **BIS003 / BIS012 (with `bis.legacy_inject_attributes_apply_rules = true`):** its fields are checked like `[Inject]`
  fields. The message names the attribute as written on the field: `'_score' is an [OldInject] field, only the injector may assign it`.
- **Derived attributes count:** a field marked with an attribute derived from a listed one is a legacy field too, as
  at runtime. A field marked with both `[Inject]` and a legacy attribute is an `[Inject]` field.

**Names.** Each name is the type's full metadata name: namespace and type, `+` before a nested type
(`OldSystem.Container+InjectAttribute`), with or without `global::`. The `Attribute` suffix is part of the name. A name
the compilation can't find is ignored without a warning: a typo, a type in an assembly the project doesn't reference,
or a name two referenced assemblies define. When the warnings stay, check the name first. Listing
`BetterInjectionSystem.Attributes.InjectAttribute` changes nothing.

**Where it is read.** The options are read per file, from the `.editorconfig` sections that cover it or from a global
config for the whole project. Each check uses the file it looks at: the suppressions and BIS012 the file declaring the
field, BIS003 the file writing it, BIS010/BIS011 the file with the `Inject` call. Set the options for every file
(`[*.cs]`, or a global config) so they agree.

**Unity:** put them in a `.globalconfig` (see [Configuring severities](#configuring-severities)): in
`Assets/Default.globalconfig`, or next to the assembly definition of the assemblies with legacy fields. Remember that a
`.globalconfig` next to an assembly definition replaces `Default.globalconfig` for that assembly, so repeat any other
options there. Sample 17 ships one next to its assembly definition:

```ini
is_global = true
bis.legacy_inject_attributes = BetterInjectionSystem.Samples.Unity._17_Fallback_Resolver.OldInjectAttribute
```

**Not covered:** the analyzer can't compare the option with the `LegacyInjectAttributes` of the fallback resolver that
is registered at runtime. An attribute listed only in the option silences the warnings on fields the injector never
sets; one listed only in `LegacyInjectAttributes` leaves its fields with the compiler warnings. Keep both lists in
sync, and remove an attribute from both once its fields are migrated to `[Inject]`.

---

## Bindings

### BIS001: As type not a base type

**Error.** `As<T>()` is given a type that the bound type does not inherit from or implement.

An alias makes a binding resolvable as one of its base classes or interfaces. A type outside that hierarchy can never
hold the instance. At runtime `As` throws an `InvalidArgumentTypeException` from the map's `Construct`, which rejects
the whole map.

```csharp
public class AudioPlayer : IAudioPlayer { }

container.Bind<AudioPlayer>().As<IInputReader>().AsSingleton();  // BIS001: 'AudioPlayer' does not inherit from or implement 'IInputReader'
container.Bind<AudioPlayer>().As<IAudioPlayer>().AsSingleton();  // OK
```

Every type argument is checked, so `As<IAudioPlayer, IInputReader>()` reports only the second one.

**Not covered:** `As(params Type[])` (the types are only known at runtime), and type arguments that are generic type
parameters. The runtime check in `As` covers those.

### BIS002: Except type not a base type

**Error.** `Except<T>()` is given a type that the bound type does not inherit from or implement.

`Except<T>()` removes an alias that `AsAll()` added. A type that isn't a base class or interface of the bound type was
never added, so excluding it is a mistake: most likely the wrong type, or a type that used to be in the hierarchy.

```csharp
public class AudioPlayer : PlayerBase, IAudioPlayer, IDisposable { }

container.Bind<AudioPlayer>().AsAll().Except<IInputReader>().AsSingleton();  // BIS002
container.Bind<AudioPlayer>().AsAll().Except<IDisposable>().AsSingleton();   // OK
container.Bind<AudioPlayer>().AsAll().Except<object>().AsSingleton();        // OK, every type derives from object
```

Unlike BIS001, `object` is not reported: excluding it is valid, it just changes nothing, because `AsAll()` never adds
`object` (`As<object>()` is rejected to keep anything from resolving by the foundational type).

**Not covered:** runtime `Type` arguments (`Except(params Type[])`) and generic type parameters. The runtime check in
`Except` covers those: like `As`, it throws an `InvalidArgumentTypeException` from the map's `Construct`, which rejects
the whole map.

---

## Inject fields

### BIS003: Inject field is assigned

**Error.** Code writes to an `[Inject]` field.

Only the injector may set an `[Inject]` field. A value set in code is either overwritten on injection, or, worse, hides
a
missing binding: the object seems to work until the injection is released and the field is cleared again.

Every kind of write is reported: an initializer (including `= null!`), an assignment anywhere (constructors, object
initializers, deconstruction), compound and `??=` assignments, `++`/`--`, and passing the field as `ref` or `out`.

```csharp
public class Player
{
    [Inject] private readonly ScoreService _score = null!;   // BIS003: '_score' is an [Inject] field, only the injector may assign it

    public Player() => _score = new ScoreService();          // BIS003
}

public class Player
{
    [Inject] private readonly ScoreService _score;            // OK, BISS001 and BISS002 remove the compiler warnings
}
```

Reading the field is fine. Fields marked with a [legacy inject attribute](#legacy-inject-attributes) are only checked
with `bis.legacy_inject_attributes_apply_rules = true`.

### BIS012: Inject field is not readonly

**Warning.** An `[Inject]` instance field is not `readonly`.

The injector sets fields through reflection and can set `readonly` ones. Marking the field `readonly` lets the compiler
reject every other write, which catches more than BIS003 can on its own.

```csharp
[Inject] private ScoreService _score;             // BIS012: '_score' is an [Inject] field, make it readonly
[Inject] private readonly ScoreService _score;    // OK
```

**Not covered:** static and const fields. The injector ignores static fields. Fields marked with a
[legacy inject attribute](#legacy-inject-attributes) are only checked with `bis.legacy_inject_attributes_apply_rules = true`.

---

## Handles

Every call into the injector returns a handle, and disposing the handle undoes what the call did. A handle that can
never
be disposed keeps its work alive until the whole map or layer is torn down. Each `Injector` method has two rules:

- **Discarded (Warning):** the result is never kept: a bare call statement, `_ = ...`, or a member used directly on the
  result, like `ResolveHandle<T>(layer).GetInstance()`. Calling `.Dispose()` directly on the result is not reported.
- **Not disposed (Info):** the handle is stored in a local that is never disposed and never handed off. Returning it,
  storing it in a field or elsewhere, passing it as an argument, or capturing it in a lambda or local function counts as
  handing it off, because someone else may dispose it. `using var` and `using (...)` dispose it.

The analysis is conservative: any use of the local that it doesn't recognize as harmless counts as a hand-off, so it
can miss a leak but doesn't report a handle that is actually disposed.

### BIS004 / BIS005: Instance handles

For `Injector.ResolveHandle<T>()`. A transient instance is only disposed, and a pooled instance only returned to its
pool, when its handle is disposed.

```csharp
var score = Injector.ResolveHandle<ScoreService>(layer).GetInstance();   // BIS004: the handle is not kept

void Print()
{
    var handle = Injector.ResolveHandle<ScoreService>(layer);            // BIS005: 'handle' is never disposed
    Debug.Log(handle.GetInstance().Score);
}

void Print()
{
    using var handle = Injector.ResolveHandle<ScoreService>(layer);      // OK
    Debug.Log(handle.GetInstance().Score);
}
```

### BIS006 / BIS007: Map handles

For `Injector.RegisterMap()` (generic and non-generic). Without the handle a map, its bindings and everything resolved
or
injected from them can only be removed by disposing the whole layer.

```csharp
Injector.RegisterMap<GameMap>(root);                      // BIS006: the map can never be removed on its own

private IInjectionMapHandle _map;
void Start()     => _map = Injector.RegisterMap<GameMap>(root);   // OK, stored in a field
void OnDestroy() => _map.Dispose();
```

### BIS008 / BIS009: Injection handles

For `Injector.Inject()` and `Injector.DeferInjection()`, which both return an `IInjectedObjectHandle`. An injected
object
stays registered until its handle is disposed; only then are its fields cleared, its transient instances disposed and
its
pooled instances returned. A deferred injection that is still pending can only be cancelled by disposing its handle, so
a
discarded one injects whenever its bindings show up and is then never released.

```csharp
void Start() => Injector.Inject(this, root);              // BIS008: the injection can never be released

private IInjectedObjectHandle _injection;
void Start()     => _injection = Injector.Inject(this, root);     // OK
void OnDestroy() => _injection.Dispose();
```

```csharp
void Awake() => Injector.DeferInjection(this, root, OnInjected);  // BIS008: can't be cancelled or released

private IInjectedObjectHandle _injection;
void Awake()     => _injection = Injector.DeferInjection(this, root, OnInjected);   // OK
void OnDestroy() => _injection.Dispose();                                         // cancels it if still pending
```

### BIS013 / BIS014: Fallback resolver handles

For `Injector.RegisterFallbackResolver()`. A fallback resolver stays registered until its handle is disposed. Without
the
handle it, and every instance resolved through it, can only be released by clearing the root layer, and no other
fallback
resolver can be registered until then. The message names the type of the resolver passed in.

```csharp
Injector.RegisterFallbackResolver(new LegacyBridge());   // BIS013: can never be unregistered on its own

private IFallbackResolverHandle _fallback;
void Awake()     => _fallback = Injector.RegisterFallbackResolver(new LegacyBridge());   // OK
void OnDestroy() => _fallback.Dispose();                                                // releases everything resolved through it
```

---

## Injection targets

### BIS010 / BIS011: Injection target without inject fields

`Injector.Inject()` throws an `InvalidInjectionTargetException` for an object without any `[Inject]` fields. The
analyzer
looks at the type of the argument at the call site (before any conversion, so `Inject<Base>(derived, layer)` checks
the derived type) and walks its base types the same way the injector does.

**BIS010 (Error):** the object can never have `[Inject]` fields, so the call always throws:

- the object is created in the call: `Injector.Inject(new Settings(), layer)`,
- its type is `sealed`,
- or its type is `private` or `internal` (or nested in one) and no derived type in the assembly declares `[Inject]`
  fields.

```csharp
public sealed class Settings { public int Volume; }

Injector.Inject(settings, layer);   // BIS010: 'Settings' has no [Inject] fields, injecting it always throws
```

**BIS011 (Info):** the declared type has no `[Inject]` fields, but the object at runtime may be a derived type that
does. The message lists up to three derived types in the assembly that declare them. Fine when that's the intent,
otherwise injection throws.

```csharp
public abstract class EnemyBase : MonoBehaviour { }
public class Goblin : EnemyBase { [Inject] private readonly ScoreService _score; }

void Spawn(EnemyBase enemy) => Injector.Inject(enemy, layer);   // BIS011: ... only works when the object is a derived type that has them, such as 'Goblin'
```

**Not covered:** arguments typed as `object`, an interface, a generic type parameter or a struct say nothing about the
runtime type. Types from other assemblies that reference BetterInjectionSystem are skipped as well: the compiler doesn't
load their private fields, so their `[Inject]` fields can't be seen. The runtime check covers all of these.

Fields marked with a [legacy inject attribute](#legacy-inject-attributes) listed in `bis.legacy_inject_attributes`
count as `[Inject]` fields here, because the injector sets them while the fallback resolver is registered. Without the
fallback resolver at runtime, injecting a target with only such fields throws all the same.

---

## Suppressions

These remove compiler warnings that are wrong for `[Inject]` fields, because the injector assigns them through
reflection. Together with BIS003 they mean an `[Inject]` field needs no initializer and gets no warnings. They apply
to fields marked with a [legacy inject attribute](#legacy-inject-attributes) listed in `bis.legacy_inject_attributes`
as well.

### BISS001: CS0649, field is never assigned

Removes CS0649 ("Field is never assigned to, and will always have its default value") on `[Inject]` fields.

### BISS002: CS8618, non-nullable field is uninitialized

Removes CS8618 ("Non-nullable field must contain a non-null value when exiting constructor") on `[Inject]` fields in a
nullable context, so no `= null!` is needed (which BIS003 would report anyway). This also works when the warning is
reported on an explicit constructor instead of on the field.
