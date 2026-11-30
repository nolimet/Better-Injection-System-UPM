#nullable enable
namespace TestSetup.CyclicDependency.Injectables
{

public struct CustomStructDependency
{
    public int Value { get; set; }
}

public class ServiceWithStructDependency
{
    public CustomStructDependency StructData;
}

public class ServiceWithNullablePrimitive
{
    public int? Counter { get; set; }
}

public class ServiceWithNullableStruct
{
    public CustomStructDependency? OptionalStruct { get; set; }
}
}
