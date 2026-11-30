#nullable enable
namespace TestSetup.Injectables
{

/// <summary>A type no test map ever binds, used to force resolve failures.</summary>
public class UnboundType { }

/// <summary>A second never bound type, used to force multiple resolve failures at once.</summary>
public class SecondUnboundType { }
}
