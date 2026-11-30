#nullable enable
using System;
using System.Collections.Generic;
using BetterInjectionSystem;
using BetterInjectionSystem.Interfaces;

namespace TestSetup.InspectorStructure
{

/// <summary>
/// A layer hierarchy filled with maps and injected targets, built by <see cref="InspectorTestStructureBuilder"/> to give the
/// injection inspector something realistic to show. Disposing it removes everything it created from the container.
/// </summary>
public sealed class InspectorTestStructure : IDisposable
{
    private readonly Dictionary<string, IInjectionLayerHandle> _layers = new();
    private readonly List<IInjectionMapHandle> _maps = new();
    private readonly List<IInjectedObjectHandle> _injectedObjects = new();
    private readonly List<object> _targets = new();
    private bool _isDisposed;

    /// <summary>The layer every other layer of the structure is created under.</summary>
    public IInjectionLayerHandle Root { get; }

    /// <summary>The seed the structure was generated with, or <c>null</c> for the fixed structure.</summary>
    public int? Seed { get; }

    /// <summary>Every layer of the structure, including <see cref="Root"/>, by name.</summary>
    public IReadOnlyDictionary<string, IInjectionLayerHandle> Layers => _layers;

    public IReadOnlyList<IInjectionMapHandle> Maps => _maps;
    public IReadOnlyList<IInjectedObjectHandle> InjectedObjects => _injectedObjects;

    /// <summary>The injected targets, kept alive for as long as the structure is.</summary>
    public IReadOnlyList<object> Targets => _targets;

    internal InspectorTestStructure(IInjectionLayerHandle parent, string rootName, int? seed)
    {
        Seed = seed;
        Root = AddLayer(parent, rootName);
    }

    internal IInjectionLayerHandle AddLayer(IInjectionLayerHandle parent, string name)
    {
        var layer = InjectionLayerManager.AddLayer(parent, name);
        _layers.Add(name, layer);
        return layer;
    }

    internal void AddMap(IInjectionLayerHandle layer, IInjectionMap map) => _maps.Add(Injector.RegisterMap(map, layer));

    internal void Inject(IInjectionLayerHandle layer, object target)
    {
        _injectedObjects.Add(Injector.Inject(target, layer));
        _targets.Add(target);
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        foreach (var injectedObject in _injectedObjects) injectedObject.Dispose();

        // Disposing the root layer also disposes every child layer and the maps registered in them.
        Root.Dispose();

        _injectedObjects.Clear();
        _targets.Clear();
        _maps.Clear();
        _layers.Clear();
    }
}
}
