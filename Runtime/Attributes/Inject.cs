using System;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Attributes
{
    /// <summary>
    /// Indicates that the decorated field should be automatically injected with a dependency.
    /// This attribute is used to mark fields within a class for dependency injection,
    /// enabling them to receive appropriate instances at runtime.
    /// </summary>
    /// <remarks>
    /// The dependency resolution process identifies fields decorated with this attribute and populates
    /// their values based on the active injection bindings. This attribute is typically applied to
    /// readonly fields where the injected value remains constant for the lifetime of the instance.
    /// </remarks>
    /// <example>
    /// Ensure that the dependency injection system is properly configured and that bindings for
    /// the required types are established. Fields marked with this attribute will automatically
    /// receive their resolved dependencies during the injection process.
    /// </example>
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    [PublicAPI]
    [MeansImplicitUse(ImplicitUseKindFlags.Assign)]
    [UnityEngine.Scripting.Preserve]
    public class InjectAttribute : Attribute { }
}
