using System.Collections.Immutable;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports <c>[Inject]</c> instance fields that are not <c>readonly</c>. Only the injector sets them, through reflection, so
    /// <c>readonly</c> lets the compiler stop code from writing them too. Static fields are left alone, the injector ignores them.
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
                var injectAttribute = start.Compilation.GetTypeByMetadataName(InjectAttributeHelper.MetadataName);
                if (injectAttribute is null) return;

                start.RegisterSymbolAction(c => AnalyzeField(c, injectAttribute), SymbolKind.Field);
            });
        }

        private static void AnalyzeField(SymbolAnalysisContext context, INamedTypeSymbol injectAttribute)
        {
            var field = (IFieldSymbol)context.Symbol;
            if (field.IsReadOnly || field.IsStatic || field.IsConst || field.IsImplicitlyDeclared) return;
            if (!InjectAttributeHelper.HasInject(field, injectAttribute)) return;

            foreach (var location in field.Locations)
                context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectFieldShouldBeReadonlyRule, location, field.Name));
        }
    }
}
