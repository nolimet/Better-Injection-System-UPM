#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public interface ICyclicInterfaceA { }

public interface ICyclicInterfaceB { }

public class InterfaceCyclicImplementationA : ICyclicInterfaceA
{
    [Inject] public readonly ICyclicInterfaceB? InterfaceB;
}

public class InterfaceCyclicImplementationB : ICyclicInterfaceB
{
    [Inject] public readonly ICyclicInterfaceA? InterfaceA;
}

/// <summary>Has no dependencies, binding it as <see cref="ICyclicInterfaceB" /> breaks the cycle between the two implementations above.</summary>
public class CleanInterfaceBImplementation : ICyclicInterfaceB { }

public interface ICleanInterface { }

public class CleanInterfaceImplementation : ICleanInterface
{
    [Inject] public readonly NonCyclicLeafService? Leaf;
}
}
