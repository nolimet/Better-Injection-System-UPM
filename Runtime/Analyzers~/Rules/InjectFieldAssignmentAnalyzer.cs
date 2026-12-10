using System.Collections.Immutable;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports every write to an <c>[Inject]</c> field: an initializer, an assignment anywhere in code (constructors and
    /// object initializers included), an increment, or passing it as <c>ref</c>/<c>out</c>. The injector owns these fields,
    /// a value written by hand is either overwritten on injection or hides a missing one. Fields marked with a legacy inject attribute
    /// are checked too when <c>bis.legacy_inject_attributes_apply_rules</c> is <c>true</c>.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class InjectFieldAssignmentAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(DiagnosticRules.InjectFieldMustNotBeAssignedRule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(start =>
            {
                var helper = InjectAttributeHelper.Create(start.Compilation, start.Options);
                if (helper is null) return;

                start.RegisterOperationAction(c => AnalyzeFieldInitializer(c, helper), OperationKind.FieldInitializer);
                start.RegisterOperationAction(c => AnalyzeFieldReference(c, helper), OperationKind.FieldReference);
            });
        }

        private static void AnalyzeFieldInitializer(OperationAnalysisContext context, InjectAttributeHelper helper)
        {
            var initializer = (IFieldInitializerOperation)context.Operation;
            var attributes = helper.For(initializer.Syntax.SyntaxTree);

            foreach (var field in initializer.InitializedFields)
                Report(context, initializer.Syntax.GetLocation(), field, attributes.GetCheckedAttributeName(field));
        }

        private static void AnalyzeFieldReference(OperationAnalysisContext context, InjectAttributeHelper helper)
        {
            var reference = (IFieldReferenceOperation)context.Operation;
            if (!IsWrittenTo(reference)) return;

            Report(context, reference.Syntax.GetLocation(), reference.Field, helper.For(reference.Syntax.SyntaxTree).GetCheckedAttributeName(reference.Field));
        }

        private static bool IsWrittenTo(IOperation reference)
        {
            // In a deconstruction, `(a, _field) = value`, the field is nested in the tuple that is assigned to.
            var target = reference;
            while (target.Parent is ITupleOperation tuple) target = tuple;

            switch (target.Parent)
            {
                // Simple, compound (`+=`), coalesce (`??=`) and deconstruction assignments, object initializers included.
                case IAssignmentOperation assignment:
                    return assignment.Target == target;
                case IIncrementOrDecrementOperation:
                    return true;
                case IArgumentOperation argument:
                    return argument.Parameter?.RefKind is RefKind.Out or RefKind.Ref;
                default:
                    return false;
            }
        }

        private static void Report(OperationAnalysisContext context, Location location, IFieldSymbol field, string? attribute)
        {
            if (attribute != null)
                context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectFieldMustNotBeAssignedRule, location, field.Name, attribute));
        }
    }
}
