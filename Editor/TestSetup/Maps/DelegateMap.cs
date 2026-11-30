#nullable enable
using System;
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.Maps
{

/// <summary>
/// A map whose Construct/Deconstruct bodies are supplied by the test.
/// Keeps one-off edge case maps out of the shared test setup.
/// </summary>
public class DelegateMap : IInjectionMap
{
    private readonly Action<DiContainer> _construct;
    private readonly Action? _deconstruct;

    public DelegateMap(Action<DiContainer> construct, Action? deconstruct = null)
    {
        _construct = construct;
        _deconstruct = deconstruct;
    }

    public void Construct(DiContainer container) => _construct(container);

    public void Deconstruct() => _deconstruct?.Invoke();
}
}
