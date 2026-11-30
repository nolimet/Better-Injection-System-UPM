#nullable enable
using System;

namespace TestSetup.Factory.Injectables
{

public interface IFactoryService
{
    string Identifier { get; }
    int Value { get; }
}

public class FactoryConstructedService : IFactoryService
{
    public string Identifier { get; }
    public int Value { get; }

    public FactoryConstructedService(string identifier, int value)
    {
        Identifier = identifier;
        Value = value;
    }
}

public class DisposableFactoryService : IDisposable
{
    public string Name { get; }
    public bool IsDisposed { get; private set; }

    public DisposableFactoryService(string name)
    {
        Name = name;
    }

    public void Dispose()
    {
        IsDisposed = true;
    }
}

public class ThrowingConstructorService
{
    public ThrowingConstructorService()
    {
        throw new InvalidOperationException("Failed to construct factory service");
    }
}
}
