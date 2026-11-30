#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class DeepChainServiceA
{
    [Inject] public readonly DeepChainServiceB? ServiceB;
}

public class DeepChainServiceB
{
    [Inject] public readonly DeepChainServiceC? ServiceC;
}

public class DeepChainServiceC
{
    [Inject] public readonly DeepChainServiceD? ServiceD;
}

public class DeepChainServiceD
{
    [Inject] public readonly DeepChainServiceE? ServiceE;
}

public class DeepChainServiceE
{
    [Inject] public readonly DeepChainServiceC? ServiceC; // Cycles back to C
}
}
