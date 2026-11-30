# 07 Transient Disposal

An `IDisposable` transient is disposed by the injector as soon as the handle it was created for is released.

**Use it when** a dependency holds a resource, such as a connection, file or native handle, and must be cleaned up
when its user is done with it.

## Setup

1. Create an empty scene.
2. Add an empty GameObject and add the **TransientDisposal** component.
3. Press Play, then stop (or remove the GameObject).

## Expected output

```
Connection #1 opened
Connection #1 runs: SELECT * FROM Players
Connection #1 closed
Connection #2 opened
Connection #2 runs: SELECT * FROM HighScores
```

and when the GameObject is destroyed:

```
Connection #2 closed
```

## Walkthrough

- **`ConnectionMap`** binds `DatabaseConnection` as a transient, so every user gets its own connection.
- **Resolved:** the `using (var handle = ...)` block resolves a connection and uses it. At the end of the block the
  handle is released and the injector calls `Dispose` on the connection.
- **Injected:** the `[Inject]` field gets a second connection. It lives as long as the injection, so it's only closed
  when `_injectionHandle` is disposed in `OnDestroy`.
- You never call `Dispose` on the connection yourself: whoever owns the handle owns the lifetime of the instance.

## Files

- `ConnectionMap.cs`: the transient binding.
- `DatabaseConnection.cs`: logs when it's opened and closed.
- `TransientDisposal.cs`: resolves one connection and injects another.
