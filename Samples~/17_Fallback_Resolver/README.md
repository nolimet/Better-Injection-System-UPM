# 17 Fallback Resolver

`Injector.RegisterFallbackResolver` plugs another injection system into the injector. Whatever no layer binds is asked
of it, so code that uses `[Inject]` can get services that still live in the old system while you migrate them one by
one.

It can also name the old system's own inject attribute, so classes that still use it are injected before you change
their attributes to `[Inject]`.

**Use it when** you're replacing an existing injection system or service locator and can't move everything over at
once, or when you want to resolve types the injector doesn't bind itself in your own way.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **FallbackResolver** component.
3. Press Play.

## Expected output

```
The fallback resolver ...LegacyBridge is in use: ...IAudioPlayer was resolved through it on layer 'root'. Open Window/Better Injection System/Inspector ...   (warning)
[Legacy audio] Score is now 10
Logged score: 10
IAudioPlayer is bound on layer 'root', but was resolved through the fallback resolver ...    (warning)
[Legacy audio] Resolved after binding the new player
Released LegacyAudioPlayer back to the old locator
HUD still has audio: False
[New audio] Resolved after the old player was removed
```

The warnings name the types with their full namespace. The first one is the only warning about what goes through the
bridge: `ScoreLogger._score` (below) isn't logged. Click **Window/Better Injection System/Inspector** in it to open the
inspector's *Fallback resolver* tab, which lists `IAudioPlayer`, `ScoreLogger._score` and everything else still to
migrate.

## Walkthrough

- **The old system:** `OldServiceLocator` stands in for the injection system being replaced. It has an
  `IAudioPlayer` registered, and can remove a service on its own.
- **The bridge:** `LegacyBridge` implements `IFallbackResolver`. `CanResolve` and `Resolve` look the type up in the old
  locator. `Release` is called once for every instance the injector got from it, when the injector lets go of it. The
  old locator owns its services so the bridge only logs it, but a system that counts references would decrement here.
  `ForceReleased` is raised when the old locator removes a service itself.
- **Bindings first:** injecting `ScoreHud` gets `ScoreService` from `ScoreMap`. Nothing binds `IAudioPlayer`, so it
  comes
  from the bridge. The first time anything goes through the fallback resolver, one warning is logged that links to the
  inspector, where you can see what still has to be migrated.
- **The old attribute:** `ScoreLogger` hasn't been migrated: its field is still marked `[OldInject]`, the old
  system's attribute. `LegacyBridge` lists `OldInjectAttribute` in `LegacyInjectAttributes`, so while the bridge is
  registered that field is injected like an `[Inject]` field (here from `ScoreMap`). It's listed in the inspector's
  *Fallback resolver* tab; no warning is logged for it, the bridge already warned once.
  Replacing `[OldInject]` with `[Inject]` migrates it; once the bridge is unregistered, `[OldInject]` no longer counts.
- **Telling the analyzer:** the analyzer can't see what `LegacyBridge` lists, so the sample's `.globalconfig` lists the
  same attribute in `bis.legacy_inject_attributes`. That treats `[OldInject]` fields like `[Inject]` fields: no
  "never assigned" warning (CS0649) on `ScoreLogger._score`, and with `bis.legacy_inject_attributes_apply_rules = true`
  the `readonly` and no-assignment rules (BIS012, BIS003) check them too. Unity reads a `.globalconfig` next to an
  assembly definition, and the imported sample's file sits next to its own one. In your project, put the
  options in `Assets/Default.globalconfig` or next to the assembly definition of the code with legacy fields, and keep
  them in sync with `LegacyInjectAttributes`.
- **A type stays with the fallback resolver:** `AudioMap` binds `NewAudioPlayer` as `IAudioPlayer`, but `IAudioPlayer`
  was
  resolved through the bridge before. It keeps coming from the bridge, so objects resolved before and after the binding
  don't end up with two different audio players. A warning says the binding was skipped.
- **Released by the old system:** when the old locator removes its audio player, the bridge raises `ForceReleased`. The
  injector clears every `[Inject]` field that holds it, like releasing a map clears the fields it injected, and doesn't
  call `Release` for it. `ScoreHud` keeps its `ScoreService`, its injection handle stays valid.
- **The binding takes over:** the old locator no longer resolves `IAudioPlayer`, so the next resolve uses `AudioMap`'s
  binding. Unregistering the fallback resolver (disposing its handle) has the same effect.
- `OnDestroy` disposes the fallback resolver's handle too. That releases everything still resolved through it.

## Inspect it

While the scene plays, open **Window > Better Injection System > Inspector**:

- The *Fallback resolver* tab shows `LegacyBridge`, the types that went through it, the layers they were resolved on,
  and whether `AudioMap` binds them yet. It lists `[OldInject]` and `ScoreLogger._score` as a field still to be
  marked `[Inject]`.
- The *Injections* tab shows, per injected field, whether it came from the fallback resolver or from a binding. A field
  cleared because the old locator released its instance is no longer listed.

## Files

- `FallbackResolver.cs`: registers the bridge and walks through the migration.
- `LegacyBridge.cs`: `OldInjectAttribute`, `OldServiceLocator` and the `LegacyBridge` fallback resolver.
- `Services.cs`: the audio players, `ScoreService`, `ScoreHud`, `ScoreLogger` and the two maps.
