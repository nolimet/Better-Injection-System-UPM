using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterInjectionSystem.Analyzers.Helpers
{
    internal static class BindingAnalysisHelper
    {
        public static bool IsBetterInjectionBindingMethod(IMethodSymbol method, string expectedMethodName)
        {
            if (method.Name != expectedMethodName)
                return false;

            var containingType = method.ContainingType;
            if (containingType is null)
                return false;

            return TryExtractBoundType(containingType, out _);
        }

        public static ITypeSymbol? GetBoundType(IMethodSymbol method, IInvocationOperation invocation)
        {
            var containingType = method.ContainingType;
            if (containingType != null && TryExtractBoundType(containingType, out var boundTypeFromContaining)) return boundTypeFromContaining;

            if (invocation.Instance?.Type is INamedTypeSymbol receiverType && TryExtractBoundType(receiverType, out var boundTypeFromReceiver)) return boundTypeFromReceiver;

            return null;
        }

        public static bool TryExtractBoundType(INamedTypeSymbol type, out ITypeSymbol? boundType)
        {
            if (IsIBindingType(type, out boundType))
                return true;

            foreach (var iface in type.AllInterfaces)
                if (IsIBindingType(iface, out boundType))
                    return true;

            boundType = null;
            return false;
        }

        public static bool IsIBindingType(INamedTypeSymbol type, out ITypeSymbol? boundType)
        {
            if ((type.Name == "IBinding" || type.Name == "IExceptBinding") &&
                type.ContainingNamespace?.ToDisplayString() == "BetterInjectionSystem.Interfaces" &&
                type.TypeArguments.Length >= 1)
            {
                boundType = type.TypeArguments[0];
                return true;
            }

            boundType = null;
            return false;
        }

        public static bool IsChildOf(ITypeSymbol boundType, ITypeSymbol targetType)
        {
            if (targetType.SpecialType == SpecialType.System_Object)
                return false;

            if (SymbolEqualityComparer.Default.Equals(boundType, targetType))
                return false;

            for (var current = boundType.BaseType; current != null; current = current.BaseType)
            {
                if (current.SpecialType == SpecialType.System_Object)
                    break;

                if (SymbolEqualityComparer.Default.Equals(current, targetType))
                    return true;
            }

            return false;
        }

        public static bool ImplementsInterface(ITypeSymbol boundType, ITypeSymbol interfaceType)
        {
            if (SymbolEqualityComparer.Default.Equals(boundType, interfaceType))
                return false;

            foreach (var iface in boundType.AllInterfaces)
                if (SymbolEqualityComparer.Default.Equals(iface, interfaceType))
                    return true;

            return false;
        }

        public static Location GetTypeArgumentLocation(IInvocationOperation invocation, int typeArgumentIndex)
        {
            if (invocation.Syntax is InvocationExpressionSyntax invocationSyntax)
            {
                SimpleNameSyntax? methodNameSyntax = null;
                if (invocationSyntax.Expression is MemberAccessExpressionSyntax memberAccess)
                    methodNameSyntax = memberAccess.Name;
                else if (invocationSyntax.Expression is SimpleNameSyntax simpleName) methodNameSyntax = simpleName;

                if (methodNameSyntax is GenericNameSyntax genericName &&
                    typeArgumentIndex >= 0 &&
                    typeArgumentIndex < genericName.TypeArgumentList.Arguments.Count)
                    return genericName.TypeArgumentList.Arguments[typeArgumentIndex].GetLocation();
            }

            return invocation.Syntax.GetLocation();
        }

        public static void ReportDiagnostic(
            OperationAnalysisContext context,
            IInvocationOperation invocation,
            int typeArgumentIndex,
            DiagnosticDescriptor rule,
            params object[] messageArgs)
        {
            var location = GetTypeArgumentLocation(invocation, typeArgumentIndex);
            var diagnostic = Diagnostic.Create(rule, location, messageArgs);
            context.ReportDiagnostic(diagnostic);
        }
    }
}
