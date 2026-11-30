using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports handles from <c>Injector.ResolveHandle&lt;T&gt;</c> that can never be disposed. A handle that is never disposed
    /// stays registered until its map is disposed, so transient instances are not disposed and pooled instances are not returned.
    /// <list type="bullet">
    /// <item>BIS004: the handle is discarded right away, e.g. <c>ResolveHandle&lt;T&gt;(layer).GetInstance()</c>.</item>
    /// <item>BIS005: the handle is stored in a local that is neither disposed nor handed off.</item>
    /// </list>
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class InstanceHandleDisposalAnalyzer : HandleDisposalAnalyzer
    {
        protected override ImmutableArray<string> MethodNames { get; } = ImmutableArray.Create("ResolveHandle");
        protected override DiagnosticDescriptor DiscardedRule => DiagnosticRules.InstanceHandleDiscardedRule;
        protected override DiagnosticDescriptor NotDisposedRule => DiagnosticRules.InstanceHandleNotDisposedRule;
    }
}
