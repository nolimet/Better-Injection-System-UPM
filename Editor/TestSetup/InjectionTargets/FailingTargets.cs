#nullable enable
using System;
using BetterInjectionSystem.Attributes;
using JetBrains.Annotations;
using TestSetup.Factory.Injectables;
using TestSetup.Injectables;

namespace TestSetup.InjectionTargets
{

/// <summary>A single field that no map binds.</summary>
public class UnresolvableTarget
{
    [Inject] public readonly UnboundType? Unbound;
}

/// <summary>Two fields that no map binds, forces the aggregate path.</summary>
// ReSharper disable UnusedMember.Global
public class MultipleUnresolvableTarget
{
    [Inject] public readonly UnboundType? Unbound;
    [Inject] public readonly SecondUnboundType? SecondUnbound;
}
// ReSharper restore UnusedMember.Global

/// <summary>One resolvable and one unresolvable field, used to verify that a failed injection sets no field at all.</summary>
public class PartiallyResolvableTarget
{
    [Inject] public readonly TypeA? Resolvable;
    [Inject] public readonly UnboundType? Unbound;
}

/// <summary>
/// A disposable field declared before a second field, used to verify that the first field is released again when creating
/// the instance for the second one throws.
/// </summary>
public class FactoryFailureTarget
{
    [Inject] public readonly DisposableFactoryService? Disposable;
    [Inject] public readonly TypeWithInterface? Failing;
}

/// <summary>No <see cref="InjectAttribute" /> anywhere on the type.</summary>
public class NoInjectFieldsTarget
{
    [UsedImplicitly]     [UnityEngine.Scripting.Preserve]
public TypeA? NotInjected;
}

/// <summary>A private field is still injected as long as it is declared on the target type itself.</summary>
public class PrivateFieldTarget
{
    [Inject] private readonly TypeA? _typeAField;

    public TypeA? PeekTypeAField => _typeAField;
}

public class PrivateInjectBase
{
    [Inject] private readonly TypeA? _privateBaseField;

    public TypeA? PeekPrivateBaseField => _privateBaseField;
}

/// <summary>Inherits a private injectable field, which reflection does not surface on the derived type.</summary>
public class InheritsPrivateInjectTarget : PrivateInjectBase { }

public class ProtectedInjectBase
{
    [Inject] protected readonly TypeA? ProtectedBaseField;

    public TypeA? PeekProtectedBaseField => ProtectedBaseField;
}

/// <summary>Inherits a protected injectable field, which reflection does surface on the derived type.</summary>
public class InheritsProtectedInjectTarget : ProtectedInjectBase { }

/// <summary>A value type target, injection writes into a boxed copy instead of the caller's struct.</summary>
public struct StructTarget
{
    [Inject] public readonly TypeA? TypeAField;
}

/// <summary>Value equality makes two distinct instances collide in the injected object cache.</summary>
public class ValueEqualityTarget : IEquatable<ValueEqualityTarget>
{
    private readonly string _key;

    public ValueEqualityTarget(string key) => _key = key;

    [Inject] public readonly TypeA? TypeAField;

    public bool Equals(ValueEqualityTarget? other) => other is not null && other._key == _key;

    public override bool Equals(object? obj) => Equals(obj as ValueEqualityTarget);

    public override int GetHashCode() => _key.GetHashCode();
}
}
