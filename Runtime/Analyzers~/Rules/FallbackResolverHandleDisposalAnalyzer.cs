using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports handles from <c>Injector.RegisterFallbackResolver</c> that can never be disposed. Without its handle the fallback resolver can only be
    /// unregistered by clearing the root layer, so everything resolved through it stays around and no other fallback resolver can be registered until then.
    /// <list type="bullet">
    /// <item>BIS013: the handle is discarded right away, e.g. <c>Injector.RegisterFallbackResolver(new LegacyBridge());</c>.</item>
    /// <item>BIS014: the handle is stored in a local that is neither disposed nor handed off.</item>
    /// </list>
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FallbackResolverHandleDisposalAnalyzer : HandleDisposalAnalyzer
    {
        protected override ImmutableArray<string> MethodNames { get; } = ImmutableArray.Create("RegisterFallbackResolver");
        protected override DiagnosticDescriptor DiscardedRule => DiagnosticRules.FallbackResolverHandleDiscardedRule;
        protected override DiagnosticDescriptor NotDisposedRule => DiagnosticRules.FallbackResolverHandleNotDisposedRule;
    }
}
