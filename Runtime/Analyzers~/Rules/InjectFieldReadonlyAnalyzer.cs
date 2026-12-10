using System.Collections.Immutable;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports <c>[Inject]</c> instance fields that are not <c>readonly</c>. Only the injector sets them, through reflection, so
    /// <c>readonly</c> lets the compiler stop code from writing them too. Static fields are left alone, the injector ignores them.
    /// Fields marked with a legacy inject attribute are checked too when <c>bis.legacy_inject_attributes_apply_rules</c> is <c>true</c>.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class InjectFieldReadonlyAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(DiagnosticRules.InjectFieldShouldBeReadonlyRule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(start =>
            {
                var helper = InjectAttributeHelper.Create(start.Compilation, start.Options);
                if (helper is null) return;

                start.RegisterSymbolAction(c => AnalyzeField(c, helper), SymbolKind.Field);
            });
        }

        private static void AnalyzeField(SymbolAnalysisContext context, InjectAttributeHelper helper)
        {
            var field = (IFieldSymbol)context.Symbol;
            if (field.IsReadOnly || field.IsStatic || field.IsConst || field.IsImplicitlyDeclared) return;

            foreach (var location in field.Locations)
            {
                var attribute = helper.For(location.SourceTree).GetCheckedAttributeName(field);
                if (attribute != null)
                    context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectFieldShouldBeReadonlyRule, location, field.Name, attribute));
            }
        }
    }
}
