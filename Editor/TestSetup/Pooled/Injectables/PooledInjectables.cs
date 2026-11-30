#nullable enable
using System;
using System.Threading;

namespace TestSetup.Pooled.Injectables
{

public interface IPooledService
{
    int Id { get; }
    string Name { get; }
}

public class PooledService : IPooledService
{
    private static int _globalCounter;

    public int Id { get; }
    public string Name { get; }

    public PooledService()
    {
        Id = Interlocked.Increment(ref _globalCounter);
        Name = $"PooledService_{Id}";
    }

    public PooledService(string name)
    {
        Id = Interlocked.Increment(ref _globalCounter);
        Name = name;
    }
}

public class DisposablePooledService : IPooledService, IDisposable
{
    private static int _globalCounter;

    public int Id { get; }
    public string Name { get; }
    public bool IsDisposed { get; private set; }

    public DisposablePooledService()
    {
        Id = Interlocked.Increment(ref _globalCounter);
        Name = $"DisposablePooledService_{Id}";
    }

    public void Dispose()
    {
        IsDisposed = true;
    }
}

public class AliasedPooledService : IPooledService
{
    private static int _globalCounter;

    public int Id { get; }
    public string Name { get; }

    public AliasedPooledService()
    {
        Id = Interlocked.Increment(ref _globalCounter);
        Name = $"AliasedPooledService_{Id}";
    }
}
}
