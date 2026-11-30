#nullable enable
using BetterInjectionSystem.Attributes;
using TestSetup.CyclicDependency.Injectables;

namespace TestSetup.CyclicDependency.Injected
{

public class GenericCyclicTarget<T>
{
    [Inject] public readonly GenericCyclicServiceA<T>? ServiceA;
}

public class GenericCleanTarget<T>
{
    [Inject] public readonly GenericCleanServiceA<T>? ServiceA;
}
}
