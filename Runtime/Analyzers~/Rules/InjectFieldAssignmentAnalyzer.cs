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
    /// a value written by hand is either overwritten on injection or hides a missing one.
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
                var injectAttribute = start.Compilation.GetTypeByMetadataName(InjectAttributeHelper.MetadataName);
                if (injectAttribute is null) return;

                start.RegisterOperationAction(c => AnalyzeFieldInitializer(c, injectAttribute), OperationKind.FieldInitializer);
                start.RegisterOperationAction(c => AnalyzeFieldReference(c, injectAttribute), OperationKind.FieldReference);
            });
        }

        private static void AnalyzeFieldInitializer(OperationAnalysisContext context, INamedTypeSymbol injectAttribute)
        {
            var initializer = (IFieldInitializerOperation)context.Operation;

            foreach (var field in initializer.InitializedFields)
                if (InjectAttributeHelper.HasInject(field, injectAttribute))
                    Report(context, initializer.Syntax.GetLocation(), field);
        }

        private static void AnalyzeFieldReference(OperationAnalysisContext context, INamedTypeSymbol injectAttribute)
        {
            var reference = (IFieldReferenceOperation)context.Operation;

            if (IsWrittenTo(reference) && InjectAttributeHelper.HasInject(reference.Field, injectAttribute))
                Report(context, reference.Syntax.GetLocation(), reference.Field);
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

        private static void Report(OperationAnalysisContext context, Location location, IFieldSymbol field) =>
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectFieldMustNotBeAssignedRule, location, field.Name));
    }
}
