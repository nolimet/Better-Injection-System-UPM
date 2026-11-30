#nullable enable
using System;
using BetterInjectionSystem.Attributes;

namespace TestSetup.ReleaseErrors
{

/// <summary>Throws from <see cref="Dispose" />, to test what releasing a handle does when the released instance fails.</summary>
public class ThrowingDisposableService : IDisposable
{
    public const string DisposeFailedMessage = "ThrowingDisposableService Dispose failed";

    public bool DisposeCalled { get; private set; }

    public void Dispose()
    {
        DisposeCalled = true;
        throw new InvalidOperationException(DisposeFailedMessage);
    }
}

public class SingleThrowingFieldTarget
{
    [Inject] public readonly ThrowingDisposableService? Service;
}

public class MultipleThrowingFieldsTarget
{
    [Inject] public readonly ThrowingDisposableService? Service1;
    [Inject] public readonly ThrowingDisposableService? Service2;
}
}
