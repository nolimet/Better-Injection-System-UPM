using System;
using System.Linq;
using System.Reflection;
using BetterInjectionSystem.Helpers;
using BetterInjectionSystem.Resolvers;

namespace BetterInjectionSystem.Data
{
    /// <summary>
    /// Reflection data for a target type that only depends on the type itself and the attributes that mark a field to inject,
    /// computed once and cached by the <see cref="ObjectResolver"/> until those attributes change.
    /// </summary>
    internal sealed class TypeInjectionInfo
    {
        public readonly FieldInfo[] InjectableFields;

        /// <summary>
        /// For each of <see cref="InjectableFields"/>, the legacy attribute of the fallback resolver that makes it injectable, <c>null</c> when it is marked <c>[Inject]</c>.
        /// </summary>
        public readonly Type[] LegacyAttributes;

        /// <summary>Whether one of <see cref="InjectableFields"/> is only injectable because of a legacy attribute.</summary>
        public readonly bool HasLegacyFields;

        /// <summary>A cycle through the declared field types, which no binding can take away.</summary>
        public readonly bool HasCyclicDependency;

        /// <summary>
        /// A field reachable from the type is declared as an interface or abstract class. A cycle through it depends on what the layer
        /// binds to it, so that part of the check is cached per layer instead (<see cref="InjectionLayer.HasCyclicDependencyThroughBindings"/>).
        /// </summary>
        public readonly bool DependsOnAbstractType;

        public TypeInjectionInfo(Type type, InjectAttributeSet injectAttributes)
        {
            HasCyclicDependency = CyclicDependencyChecker.HasCyclicDependency(type, null, injectAttributes);
            DependsOnAbstractType = !HasCyclicDependency && CyclicDependencyChecker.DependsOnAbstractType(type, injectAttributes);
            InjectableFields = HasCyclicDependency
                ? Array.Empty<FieldInfo>()
                : type.GetAllFields().Where(injectAttributes.IsInjectable).ToArray();
            LegacyAttributes = InjectableFields.Select(injectAttributes.GetLegacyAttribute).ToArray();
            HasLegacyFields = LegacyAttributes.Any(x => x != null);
        }
    }
}
