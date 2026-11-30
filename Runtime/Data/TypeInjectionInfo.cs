using System;
using System.Linq;
using System.Reflection;
using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Resolvers;

namespace BetterInjectionSystem.Data
{
    /// <summary>
    /// Reflection data for a target type that only depends on the type itself, computed once and cached by the <see cref="ObjectResolver"/>.
    /// </summary>
    internal sealed class TypeInjectionInfo
    {
        public readonly FieldInfo[] InjectableFields;

        /// <summary>A cycle through the declared field types, which no binding can take away.</summary>
        public readonly bool HasCyclicDependency;

        /// <summary>
        /// A field reachable from the type is declared as an interface or abstract class. A cycle through it depends on what the layer
        /// binds to it, so that part of the check is cached per layer instead (<see cref="InjectionLayer.HasCyclicDependencyThroughBindings"/>).
        /// </summary>
        public readonly bool DependsOnAbstractType;

        public TypeInjectionInfo(Type type)
        {
            HasCyclicDependency = CyclicDependencyChecker.HasCyclicDependency(type);
            DependsOnAbstractType = !HasCyclicDependency && CyclicDependencyChecker.DependsOnAbstractType(type);
            InjectableFields = HasCyclicDependency
                ? Array.Empty<FieldInfo>()
                : type.GetAllFields().Where(x => Attribute.IsDefined(x, typeof(InjectAttribute))).ToArray();
        }
    }
}
