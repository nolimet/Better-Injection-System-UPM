#nullable enable
using System;

namespace TestSetup.Cached.Injectables
{

public interface ICachedService
{
    Guid Id { get; }
}

public class CachedService : ICachedService
{
    public Guid Id { get; } = Guid.NewGuid();
}

public class DisposableCachedService : ICachedService, IDisposable
{
    public Guid Id { get; } = Guid.NewGuid();
    public bool IsDisposed { get; private set; }
    public int DisposeCount { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
        DisposeCount++;
    }
}

public class ThrowingOnDisposeCachedService : IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;
        throw new InvalidOperationException("Exception during Dispose");
    }
}
}
