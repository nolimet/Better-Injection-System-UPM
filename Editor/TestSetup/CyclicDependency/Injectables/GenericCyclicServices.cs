#nullable enable
using BetterInjectionSystem.Attributes;

namespace TestSetup.CyclicDependency.Injectables
{

public class GenericSelfCyclicNode<T>
{
    [Inject] public readonly GenericSelfCyclicNode<T>? Next;
}

public class GenericCyclicServiceA<T>
{
    [Inject] public readonly GenericCyclicServiceB<T>? ServiceB;
}

public class GenericCyclicServiceB<T>
{
    [Inject] public readonly GenericCyclicServiceA<T>? ServiceA;
}

public class GenericCleanServiceA<T>
{
    [Inject] public readonly GenericCleanServiceB<T>? ServiceB;
}

public class GenericCleanServiceB<T>
{
    public T? Value { get; set; }
}
}
