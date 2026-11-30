using System.Collections.Immutable;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterInjectionSystem.Analyzers.Rules
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ExceptBindingAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(DiagnosticRules.BoundTypeMustInheritFromExceptTargetRule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        }

        private static void AnalyzeInvocation(OperationAnalysisContext context)
        {
            var invocation = (IInvocationOperation)context.Operation;
            var method = invocation.TargetMethod;

            if (!BindingAnalysisHelper.IsBetterInjectionBindingMethod(method, "Except"))
                return;

            var boundType = BindingAnalysisHelper.GetBoundType(method, invocation);
            if (boundType == null || boundType.TypeKind == TypeKind.TypeParameter)
                return;

            for (var i = 0; i < method.TypeArguments.Length; i++)
            {
                var typeArgument = method.TypeArguments[i];

                //Every type derives from object, so excluding it is valid (it is never registered, As<object>() is rejected instead)
                if (typeArgument.TypeKind == TypeKind.TypeParameter || typeArgument.SpecialType == SpecialType.System_Object)
                    continue;

                var isInherited = BindingAnalysisHelper.IsChildOf(boundType, typeArgument);
                var isImplemented = BindingAnalysisHelper.ImplementsInterface(boundType, typeArgument);

                if (!isInherited && !isImplemented)
                {
                    BindingAnalysisHelper.ReportDiagnostic(
                        context,
                        invocation,
                        i,
                        DiagnosticRules.BoundTypeMustInheritFromExceptTargetRule,
                        boundType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        typeArgument.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
                }
            }
        }
    }
}
