using System.Collections.Immutable;
using System.Globalization;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Suppressors
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class InjectFieldSuppressor : DiagnosticSuppressor
    {
        private static readonly SuppressionDescriptor NeverAssigned = new(
            id: DiagnosticRules.InjectFieldNeverAssignedSuppressionId,
            suppressedDiagnosticId: "CS0649",
            justification: "Field is assigned by BetterInjectionSystem via reflection.");

        private static readonly SuppressionDescriptor NonNullableUninitialized = new(
            id: DiagnosticRules.InjectFieldNonNullableSuppressionId,
            suppressedDiagnosticId: "CS8618",
            justification: "Field is assigned by BetterInjectionSystem via reflection.");

        public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
            => ImmutableArray.Create(NeverAssigned, NonNullableUninitialized);

        public override void ReportSuppressions(SuppressionAnalysisContext context)
        {
            var helper = InjectAttributeHelper.Create(context.Compilation, context.Options);
            if (helper is null) return;

            foreach (var diagnostic in context.ReportedDiagnostics)
            {
                var tree = diagnostic.Location.SourceTree;
                if (tree is null) continue;

                var node = tree.GetRoot(context.CancellationToken)
                    .FindNode(diagnostic.Location.SourceSpan);
                var symbol = context.GetSemanticModel(tree)
                    .GetDeclaredSymbol(node, context.CancellationToken);

                var descriptor = diagnostic.Id == NeverAssigned.SuppressedDiagnosticId ? NeverAssigned : NonNullableUninitialized;
                if (IsInjectedField(symbol, diagnostic, helper.For(tree)))
                    context.ReportSuppression(Suppression.Create(descriptor, diagnostic));
            }
        }

        /// <summary>Marked <c>[Inject]</c>, or with one of the legacy inject attributes configured for the file (<c>bis.legacy_inject_attributes</c>).</summary>
        private static bool IsInjectedField(ISymbol? symbol, Diagnostic diagnostic, InjectAttributes attributes)
        {
            if (symbol is IFieldSymbol field) return attributes.IsInjected(field);

            // With an explicit constructor CS8618 is reported on that constructor, only the message names the field.
            if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
                foreach (var member in constructor.ContainingType.GetMembers())
                    if (member is IFieldSymbol candidate && message.Contains($"'{candidate.Name}'"))
                        return attributes.IsInjected(candidate);
            }

            return false;
        }
    }
}
