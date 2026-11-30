using Microsoft.CodeAnalysis;

namespace BetterInjectionSystem.Analyzers.Helpers
{
    internal static class InjectAttributeHelper
    {
        public const string MetadataName = "BetterInjectionSystem.Attributes.InjectAttribute";

        public static bool HasInject(IFieldSymbol field, INamedTypeSymbol injectAttribute)
        {
            foreach (var attribute in field.OriginalDefinition.GetAttributes())
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, injectAttribute))
                    return true;

            return false;
        }

        /// <summary>True when <paramref name="type"/> itself declares an <c>[Inject]</c> instance field, inherited ones are not checked.</summary>
        public static bool DeclaresInjectField(INamedTypeSymbol type, INamedTypeSymbol injectAttribute)
        {
            foreach (var member in type.GetMembers())
                if (member is IFieldSymbol { IsStatic: false } field && HasInject(field, injectAttribute))
                    return true;

            return false;
        }
    }
}
