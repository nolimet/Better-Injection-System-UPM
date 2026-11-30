# 06 Pooling

Renting instances from a pool with `AsPooled(...)`, warming the pool up front with `NonLazy()`, and returning instances
by disposing their handle.

**Use it when** objects are created and thrown away often, such as bullets, particles or enemies, and you want to reuse
them instead of allocating new ones.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **PoolingUsage** component.
3. Optionally change **Fire Interval** and **Bullet Lifetime** in the inspector.
4. Press Play.

## Expected output

```
Bullets created by the warmup: 5
Bullet #1 fired 1 time(s), bullets created in total: 5
Bullet #2 fired 1 time(s), bullets created in total: 5
...
Bullet #1 fired 2 time(s), bullets created in total: 5
```

With the default settings (a bullet every 0.25 s that flies for 1 s) about 4 bullets are in the air at once, so the 5
warmed-up bullets are reused and the total stays at 5. Make the lifetime longer than 5 intervals and you'll see new
bullets being created.

## Walkthrough

- **`PoolingMap`** binds `Bind<Bullet>().AsPooled(maxPoolSize: 10, poolWarmup: 5).NonLazy()`. `NonLazy()` creates the 5
  warmup instances while the map is registered, instead of on the first resolve.
- Each `Fly()` coroutine resolves a bullet, which **rents** it from the pool, and disposes the handle a second later,
  which **returns** it. `TimesFired` shows the same objects being fired again.
- `maxPoolSize` is how many instances the pool keeps when they're returned.
- `OnDestroy` disposes the map, which also releases the handles of bullets still in flight.

## Files

- `PoolingMap.cs`: the pooled binding.
- `Bullet.cs`: counts how many bullets were ever created.
- `PoolingUsage.cs`: fires bullets and returns them to the pool.
