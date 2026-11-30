using System.Collections.Immutable;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterInjectionSystem.Analyzers.Rules
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class AsBindingAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(DiagnosticRules.BoundTypeMustInheritFromAsTargetRule);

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

            if (!BindingAnalysisHelper.IsBetterInjectionBindingMethod(method, "As"))
                return;

            var boundType = BindingAnalysisHelper.GetBoundType(method, invocation);

            for (var i = 0; i < method.TypeArguments.Length; i++)
            {
                var typeArgument = method.TypeArguments[i];

                if (typeArgument.TypeKind == TypeKind.TypeParameter)
                    continue;

                if (boundType != null && boundType.TypeKind != TypeKind.TypeParameter)
                {
                    var isInherited = BindingAnalysisHelper.IsChildOf(boundType, typeArgument);
                    var isImplemented = BindingAnalysisHelper.ImplementsInterface(boundType, typeArgument);

                    if (!isInherited && !isImplemented)
                    {
                        BindingAnalysisHelper.ReportDiagnostic(
                            context,
                            invocation,
                            i,
                            DiagnosticRules.BoundTypeMustInheritFromAsTargetRule,
                            boundType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                            typeArgument.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
                    }
                }
            }
        }
    }
}
