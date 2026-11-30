# 15 Putting It Together

A small game loop combining several features: an application layer, a level layer under it, a factory that passes
services on, and a pooled enemy spawner.

**Use it when** you want to see how the pieces fit in a realistic setup, after going through the earlier samples.

## Setup

1. Create an empty scene.
2. Add an empty GameObject with the **AppInstaller** component.
3. Add an empty GameObject with the **LevelInstaller** component (optionally change **Max Enemies**).
4. Add an empty GameObject with the **EnemySpawner** component (optionally change **Spawn Interval** and
   **Max Enemy Lifetime**).
5. Press Play.

## Expected output

```
Sound effects loaded
*explosion*
Enemy #1 defeated, score: 100
*explosion*
Enemy #3 defeated, score: 200
...
Level complete!
```

The enemies are defeated in random order and the numbers repeat, because they come from a pool of 5 and are reused.

## Walkthrough

- **Application layer:** `AppInstaller` (execution order -2000) binds `SoundEffects` on the root layer as
  `AsSingleton().NonLazy()`, so it's loaded at startup instead of halfway through the first level.
- **Level layer:** `LevelInstaller` (execution order -1000) creates a named `"Level"` layer under the root. Because it's
  a child of the root, the level can use the application services too.
- **Injecting the installer itself:** the installer first gets `SoundEffects` injected from the root, then registers
  itself as the level's map. Its factory `() => new Enemy(_sounds, _score)` hands those services to every enemy
  through the constructor.
- **Pooled enemies:** enemies are bound `AsPooled(_maxEnemies, _maxEnemies).NonLazy()`, so the whole pool is created
  up front.
- **Spawner:** `EnemySpawner` looks up the level layer by name and injects the `LevelScore`. Every `Fight()` rents an
  enemy with `using var enemy = ResolveHandle<Enemy>(...)`. When the coroutine ends the handle is released and the enemy
  goes back to the pool.
- **Ending the level:** when the level installer is destroyed it disposes the level layer. That releases the score,
  the pool and everything injected from that layer. The application layer and its sound effects stay.

## Files

- `AppInstaller.cs`: the application-wide services.
- `LevelInstaller.cs`: the level layer, its score and the enemy pool.
- `EnemySpawner.cs`: spawns and defeats enemies until the level is complete.
- `GameServices.cs`: `SoundEffects`, `LevelScore` and `Enemy`.
