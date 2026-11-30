using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports handles from <c>Injector.Inject</c> and <c>Injector.DeferInjection</c> that can never be disposed. The injected object
    /// stays registered with the injector until its handle is disposed, so its transient instances are not disposed and its pooled
    /// instances are not returned. A deferred injection that is still pending can only be cancelled through its handle.
    /// <list type="bullet">
    /// <item>BIS008: the handle is discarded right away, e.g. <c>Injector.Inject(this, layer);</c> or <c>Injector.DeferInjection(this, layer, Start);</c>.</item>
    /// <item>BIS009: the handle is stored in a local that is neither disposed nor handed off.</item>
    /// </list>
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class InjectionHandleDisposalAnalyzer : HandleDisposalAnalyzer
    {
        protected override ImmutableArray<string> MethodNames { get; } = ImmutableArray.Create("Inject", "DeferInjection");
        protected override DiagnosticDescriptor DiscardedRule => DiagnosticRules.InjectionHandleDiscardedRule;
        protected override DiagnosticDescriptor NotDisposedRule => DiagnosticRules.InjectionHandleNotDisposedRule;
    }
}
