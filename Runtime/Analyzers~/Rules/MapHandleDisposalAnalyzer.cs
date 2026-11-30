using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports handles from <c>Injector.RegisterMap</c> that can never be disposed. Without its handle a map can only be removed by
    /// disposing its whole layer, so its bindings, and everything resolved or injected from them, stay around until then.
    /// <list type="bullet">
    /// <item>BIS006: the handle is discarded right away, e.g. <c>Injector.RegisterMap&lt;GameMap&gt;(layer);</c>.</item>
    /// <item>BIS007: the handle is stored in a local that is neither disposed nor handed off.</item>
    /// </list>
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class MapHandleDisposalAnalyzer : HandleDisposalAnalyzer
    {
        protected override ImmutableArray<string> MethodNames { get; } = ImmutableArray.Create("RegisterMap");
        protected override DiagnosticDescriptor DiscardedRule => DiagnosticRules.MapHandleDiscardedRule;
        protected override DiagnosticDescriptor NotDisposedRule => DiagnosticRules.MapHandleNotDisposedRule;
    }
}
