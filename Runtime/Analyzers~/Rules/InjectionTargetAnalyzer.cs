using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using BetterInjectionSystem.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace BetterInjectionSystem.Analyzers.Rules
{
    /// <summary>
    /// Reports <c>Injector.Inject</c> calls whose target type has no <c>[Inject]</c> fields, the injector throws on those at runtime.
    /// <list type="bullet">
    /// <item>BIS010 (error): the object can't be a derived type with <c>[Inject]</c> fields. It is created in the call, its type is
    /// sealed, or its type is private or internal and no derived type in this assembly declares <c>[Inject]</c> fields.</item>
    /// <item>BIS011 (info): the type is a base class. Either derived types in this assembly declare <c>[Inject]</c> fields, or the type
    /// is public and may be derived from elsewhere.</item>
    /// </list>
    /// Fields marked with a legacy inject attribute listed in <c>bis.legacy_inject_attributes</c> count as <c>[Inject]</c> fields, the injector
    /// sets them while the fallback resolver that lists them is registered.
    /// The runtime check in the injector stays, it covers what this analyzer can't see or what is suppressed.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class InjectionTargetAnalyzer : DiagnosticAnalyzer
    {
        private const string InjectorMetadataName = "BetterInjectionSystem.Injector";
        private const string InjectMethodName = "Inject";
        private const int MaxListedDerivedTypes = 3;

        private enum InjectFieldState
        {
            None,
            Present,

            /// <summary>
            /// A type in the hierarchy comes from another assembly that can use <c>[Inject]</c> (or a legacy inject attribute). The compiler does not import the private
            /// fields of referenced assemblies, so whether it declares any can't be known.
            /// </summary>
            Unknown
        }

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(DiagnosticRules.InjectionTargetHasNoInjectFieldsRule, DiagnosticRules.InjectionTargetMayHaveNoInjectFieldsRule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();

            context.RegisterCompilationStartAction(start =>
            {
                var injector = start.Compilation.GetTypeByMetadataName(InjectorMetadataName);
                var helper = InjectAttributeHelper.Create(start.Compilation, start.Options);
                if (injector is null || helper is null) return;

                var compilation = start.Compilation;
                // Only built when a target without [Inject] fields is found, most compilations never need it. One per configured set of attributes.
                var typesDeclaringInjectFields = new ConcurrentDictionary<InjectAttributes, Lazy<ImmutableArray<INamedTypeSymbol>>>();
                ImmutableArray<INamedTypeSymbol> TypesDeclaringInjectFields(InjectAttributes attributes) =>
                    typesDeclaringInjectFields.GetOrAdd(attributes, a => new Lazy<ImmutableArray<INamedTypeSymbol>>(() => CollectTypesDeclaringInjectFields(compilation.Assembly.GlobalNamespace, a))).Value;

                start.RegisterOperationAction(c => AnalyzeInvocation(c, injector, helper, TypesDeclaringInjectFields), OperationKind.Invocation);
            });
        }

        private static void AnalyzeInvocation(OperationAnalysisContext context, INamedTypeSymbol injector, InjectAttributeHelper helper,
            Func<InjectAttributes, ImmutableArray<INamedTypeSymbol>> typesDeclaringInjectFields)
        {
            var invocation = (IInvocationOperation)context.Operation;
            var method = invocation.TargetMethod;
            if (method.Name != InjectMethodName || !SymbolEqualityComparer.Default.Equals(method.ContainingType, injector)) return;

            var argument = invocation.Arguments.FirstOrDefault(a => a.Parameter?.Ordinal == 0);
            if (argument is null) return;

            // The type before any conversion is the most precise one, `Inject<Base>(derived, layer)` checks the derived type.
            var target = SkipConversions(argument.Value);

            // object, interfaces, type parameters and structs say nothing about the runtime type, the injector checks those.
            if (target.Type is not INamedTypeSymbol { TypeKind: TypeKind.Class } type || type.SpecialType == SpecialType.System_Object) return;

            var attributes = helper.For(invocation.Syntax.SyntaxTree);
            if (GetInjectFieldState(type, attributes, context.Compilation) != InjectFieldState.None) return;

            var location = argument.Syntax.GetLocation();

            if (target is IObjectCreationOperation || type.IsSealed)
            {
                context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectionTargetHasNoInjectFieldsRule, location, type.Name));
                return;
            }

            var derivedTypes = typesDeclaringInjectFields(attributes)
                .Where(candidate => InheritsFrom(candidate, type))
                .Select(candidate => candidate.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            if (derivedTypes.Count > 0)
            {
                var listed = string.Join(", ", derivedTypes.Take(MaxListedDerivedTypes).Select(name => $"'{name}'"));
                if (derivedTypes.Count > MaxListedDerivedTypes) listed += ", ...";
                context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectionTargetMayHaveNoInjectFieldsRule, location, type.Name, $", such as {listed}"));
                return;
            }

            // Nothing derives from it here and nothing outside this assembly can, so no runtime type can have [Inject] fields.
            if (!CanBeDerivedFromOutsideAssembly(type))
            {
                context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectionTargetHasNoInjectFieldsRule, location, type.Name));
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.InjectionTargetMayHaveNoInjectFieldsRule, location, type.Name, string.Empty));
        }

        /// <summary>
        /// Walks the type and its base types the same way the injector does, <c>object</c> excluded. An assembly that doesn't reference the
        /// injection system or a legacy inject attribute, such as UnityEngine or the BCL, can't declare injected fields.
        /// </summary>
        private static InjectFieldState GetInjectFieldState(INamedTypeSymbol type, InjectAttributes attributes, Compilation compilation)
        {
            for (var current = type; current != null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
            {
                if (attributes.DeclaresInjectedField(current)) return InjectFieldState.Present;
                if (!SymbolEqualityComparer.Default.Equals(current.ContainingAssembly, compilation.Assembly) &&
                    attributes.CanDeclareInjectedFields(current.ContainingAssembly))
                    return InjectFieldState.Unknown;
            }

            return InjectFieldState.None;
        }

        private static bool InheritsFrom(INamedTypeSymbol candidate, INamedTypeSymbol baseType)
        {
            for (var current = candidate.BaseType; current != null; current = current.BaseType)
                if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType.OriginalDefinition))
                    return true;

            return false;
        }

        /// <summary>False when the type, or a type it is nested in, is private or internal.</summary>
        private static bool CanBeDerivedFromOutsideAssembly(INamedTypeSymbol type)
        {
            for (var current = type; current != null; current = current.ContainingType)
                if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
                    return false;

            return true;
        }

        private static ImmutableArray<INamedTypeSymbol> CollectTypesDeclaringInjectFields(INamespaceSymbol globalNamespace, InjectAttributes attributes)
        {
            var result = ImmutableArray.CreateBuilder<INamedTypeSymbol>();
            var pending = new Stack<INamespaceOrTypeSymbol>();
            pending.Push(globalNamespace);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (current is INamespaceSymbol ns)
                {
                    foreach (var member in ns.GetMembers())
                        pending.Push(member);
                }
                else if (current is INamedTypeSymbol type)
                {
                    if (type.TypeKind == TypeKind.Class && attributes.DeclaresInjectedField(type)) result.Add(type);
                    foreach (var nested in type.GetTypeMembers())
                        pending.Push(nested);
                }
            }

            return result.ToImmutable();
        }

        private static IOperation SkipConversions(IOperation operation)
        {
            while (operation is IConversionOperation conversion) operation = conversion.Operand;
            return operation;
        }
    }
}
