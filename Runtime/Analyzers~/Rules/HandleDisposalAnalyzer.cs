using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports handles returned by an <c>Injector</c> method that can never be disposed. Each derived analyzer covers the methods
    /// returning one kind of handle, with its own pair of rules:
    /// <list type="bullet">
    /// <item>Discarded: the handle is not kept at all, e.g. <c>ResolveHandle&lt;T&gt;(layer).GetInstance()</c>.</item>
    /// <item>Not disposed: the handle is stored in a local that is neither disposed nor handed off. Returning it, storing it outside the
    /// local, passing it as an argument or capturing it in a lambda hands ownership to someone else, so those are not reported.</item>
    /// </list>
    /// </summary>
    public abstract class HandleDisposalAnalyzer : DiagnosticAnalyzer
    {
        private const string InjectorMetadataName = "BetterInjectionSystem.Injector";

        /// <summary>The names of the <c>Injector</c> methods whose handles are checked.</summary>
        protected abstract ImmutableArray<string> MethodNames { get; }

        protected abstract DiagnosticDescriptor DiscardedRule { get; }
        protected abstract DiagnosticDescriptor NotDisposedRule { get; }

        /// <summary>
        /// The name shown in the discarded message as <c>{0}</c>: the type argument, or the type of the given argument for the non-generic
        /// overloads. The message gets the name of the called method as <c>{1}</c>.
        /// </summary>
        protected virtual string GetSubjectName(IInvocationOperation invocation)
        {
            var method = invocation.TargetMethod;
            if (method.TypeArguments.Length == 1) return method.TypeArguments[0].Name;

            if (invocation.Arguments.Length > 0 && GetUnconvertedType(invocation.Arguments[0].Value) is { } argumentType)
                return argumentType.Name;

            return method.Name;
        }

        public sealed override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DiscardedRule, NotDisposedRule);

        public sealed override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(start =>
            {
                var injector = start.Compilation.GetTypeByMetadataName(InjectorMetadataName);
                if (injector is null) return;

                start.RegisterOperationAction(c => AnalyzeInvocation(c, injector), OperationKind.Invocation);
            });
        }

        private void AnalyzeInvocation(OperationAnalysisContext context, INamedTypeSymbol injector)
        {
            var invocation = (IInvocationOperation)context.Operation;
            var method = invocation.TargetMethod;
            if (!MethodNames.Contains(method.Name) || !SymbolEqualityComparer.Default.Equals(method.ContainingType, injector)) return;

            var usage = SkipConversions(invocation);

            if (IsDiscarded(usage))
            {
                context.ReportDiagnostic(Diagnostic.Create(DiscardedRule, invocation.Syntax.GetLocation(), GetSubjectName(invocation), method.Name));
                return;
            }

            if (TryGetAssignedLocal(usage, out var local, out var isUsingDeclaration) && !isUsingDeclaration && !IsDisposedOrHandedOff(usage, local))
                context.ReportDiagnostic(Diagnostic.Create(NotDisposedRule, invocation.Syntax.GetLocation(), local.Name));
        }

        /*---------------------------------- DISCARDED HANDLES ----------------------------------*/

        private static bool IsDiscarded(IOperation usage)
        {
            switch (usage.Parent)
            {
                case IExpressionStatementOperation:
                    return true;
                case ISimpleAssignmentOperation assignment:
                    return assignment.Value == usage && assignment.Target is IDiscardOperation;
                // A member is used straight on the result, e.g. `.GetInstance()`, the handle itself is never kept.
                case IInvocationOperation call when call.Instance == usage:
                    return !IsDispose(call.TargetMethod);
                case IPropertyReferenceOperation property:
                    return property.Instance == usage;
                case IConditionalAccessOperation conditional when conditional.Operation == usage:
                    return !IsDispose(conditional.WhenNotNull);
                default:
                    return false;
            }
        }

        /*---------------------------------- LOCALS THAT ARE NEVER DISPOSED ----------------------------------*/

        private static bool TryGetAssignedLocal(IOperation usage, out ILocalSymbol local, out bool isUsingDeclaration)
        {
            local = null!;
            isUsingDeclaration = false;

            switch (usage.Parent)
            {
                case IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator }:
                    local = declarator.Symbol;
                    // `using var handle = ...` and `using (var handle = ...)` both dispose the local.
                    isUsingDeclaration = declarator.Parent?.Parent?.Parent is IUsingDeclarationOperation or IUsingOperation;
                    return true;
                case ISimpleAssignmentOperation { Target: ILocalReferenceOperation target } assignment when assignment.Value == usage:
                    local = target.Local;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Looks at every reference to <paramref name="local"/> in the method. Only uses that are known to keep the handle in this
        /// method count as harmless, anything else is treated as a hand-off, so an unknown use never causes a false report.
        /// </summary>
        private static bool IsDisposedOrHandedOff(IOperation assignedValue, ILocalSymbol local)
        {
            var root = assignedValue;
            while (root.Parent != null) root = root.Parent;

            var declaringFunction = GetEnclosingFunction(assignedValue);

            foreach (var operation in root.Descendants())
            {
                if (operation is not ILocalReferenceOperation reference || !SymbolEqualityComparer.Default.Equals(reference.Local, local)) continue;

                // Captured by a lambda or local function, which may run, or be kept, after this method returns.
                if (GetEnclosingFunction(reference) != declaringFunction) return true;
                if (!IsKeptInMethod(SkipConversions(reference))) return true;
            }

            return false;
        }

        /// <summary>True when this use neither disposes the handle nor lets it leave the method.</summary>
        private static bool IsKeptInMethod(IOperation usage)
        {
            switch (usage.Parent)
            {
                case IInvocationOperation call when call.Instance == usage:
                    return !IsDispose(call.TargetMethod);
                case IPropertyReferenceOperation property when property.Instance == usage:
                    return true;
                case IConditionalAccessOperation conditional when conditional.Operation == usage:
                    return !IsDispose(conditional.WhenNotNull);
                case ISimpleAssignmentOperation assignment when assignment.Target == usage:
                    return true;
                case ISimpleAssignmentOperation assignment when assignment.Value == usage:
                    return assignment.Target is IDiscardOperation;
                case IBinaryOperation:
                case IIsPatternOperation:
                case IIsTypeOperation:
                    return true;
                default:
                    return false;
            }
        }

        /*---------------------------------- SHARED ----------------------------------*/

        private static IOperation SkipConversions(IOperation operation)
        {
            while (operation.Parent is IConversionOperation conversion) operation = conversion;
            return operation;
        }

        private static ITypeSymbol? GetUnconvertedType(IOperation operation)
        {
            while (operation is IConversionOperation conversion) operation = conversion.Operand;
            return operation.Type;
        }

        private static bool IsDispose(IOperation operation) =>
            operation is IInvocationOperation invocation && IsDispose(invocation.TargetMethod);

        private static bool IsDispose(IMethodSymbol method) => method.Name == nameof(IDisposable.Dispose) && method.Parameters.IsEmpty;

        private static IOperation? GetEnclosingFunction(IOperation operation)
        {
            for (var current = operation.Parent; current != null; current = current.Parent)
                if (current is IAnonymousFunctionOperation or ILocalFunctionOperation)
                    return current;

            return null;
        }
    }
}
