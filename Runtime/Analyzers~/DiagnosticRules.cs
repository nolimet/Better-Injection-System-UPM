using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

[assembly: InternalsVisibleTo("Unit-Tests")]

namespace BetterInjectionSystem.Analyzers
{
    internal static class DiagnosticRules
    {
        public const string Category = "BetterInjectionSystem.Binding";
        public const string InjectionCategory = "BetterInjectionSystem.Injection";
        public const string HandleCategory = "BetterInjectionSystem.Handles";

        public const string BoundTypeMustInheritFromAsTargetId = "BIS001";
        public const string BoundTypeMustInheritFromExceptTargetId = "BIS002";
        public const string InjectFieldMustNotBeAssignedId = "BIS003";
        public const string InstanceHandleDiscardedId = "BIS004";
        public const string InstanceHandleNotDisposedId = "BIS005";
        public const string MapHandleDiscardedId = "BIS006";
        public const string MapHandleNotDisposedId = "BIS007";
        public const string InjectionHandleDiscardedId = "BIS008";
        public const string InjectionHandleNotDisposedId = "BIS009";
        public const string InjectionTargetHasNoInjectFieldsId = "BIS010";
        public const string InjectionTargetMayHaveNoInjectFieldsId = "BIS011";
        public const string InjectFieldShouldBeReadonlyId = "BIS012";
        public const string FallbackResolverHandleDiscardedId = "BIS013";
        public const string FallbackResolverHandleNotDisposedId = "BIS014";

        // Suppressions use their own prefix so they can never collide with the ids of the rules above.
        public const string InjectFieldNeverAssignedSuppressionId = "BISS001";
        public const string InjectFieldNonNullableSuppressionId = "BISS002";

        public static readonly DiagnosticDescriptor BoundTypeMustInheritFromAsTargetRule = new(
            id: BoundTypeMustInheritFromAsTargetId,
            title: "Bound type must inherit from or implement As target type",
            messageFormat: "Bound type '{0}' does not inherit from or implement '{1}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "As<T>() target type must be a base class of the bound type or an interface implemented by the bound type.");

        public static readonly DiagnosticDescriptor BoundTypeMustInheritFromExceptTargetRule = new(
            id: BoundTypeMustInheritFromExceptTargetId,
            title: "Bound type must inherit from or implement Except target type",
            messageFormat: "Bound type '{0}' does not inherit from or implement '{1}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Except<T>() target type must be a base class of the bound type or an interface implemented by the bound type.");

        public static readonly DiagnosticDescriptor InjectFieldMustNotBeAssignedRule = new(
            id: InjectFieldMustNotBeAssignedId,
            title: "Injected fields must not be assigned",
            messageFormat: "'{0}' is an [{1}] field, only the injector may assign it",
            category: InjectionCategory,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Fields marked [Inject] are assigned by the injector. A value assigned in code, including an initializer such as '= null!', is overwritten on injection or hides a missing binding. The nullable and never-assigned warnings on these fields are already suppressed, so no initializer is needed. With bis.legacy_inject_attributes_apply_rules = true, fields marked with a legacy inject attribute listed in bis.legacy_inject_attributes are checked as well.");

        public static readonly DiagnosticDescriptor InstanceHandleDiscardedRule = new(
            id: InstanceHandleDiscardedId,
            title: "Instance handle is discarded",
            messageFormat: "The handle returned by 'ResolveHandle<{0}>' is not kept, so it can never be disposed",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A handle stays registered until it is disposed. A transient instance is only disposed, and a pooled instance only returned to its pool, when its handle is disposed. Keep the handle in a using, or dispose it when done.");

        public static readonly DiagnosticDescriptor InstanceHandleNotDisposedRule = new(
            id: InstanceHandleNotDisposedId,
            title: "Instance handle is never disposed",
            messageFormat: "Handle '{0}' is never disposed and is not handed off; dispose it or declare it with using",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: "A handle stored in a local is neither disposed nor returned, stored, passed on or captured. It stays registered until its map is disposed, so a transient instance is not disposed and a pooled instance is not returned to its pool.");

        public static readonly DiagnosticDescriptor MapHandleDiscardedRule = new(
            id: MapHandleDiscardedId,
            title: "Map handle is discarded",
            messageFormat: "The handle returned by 'RegisterMap' for '{0}' is not kept, so the map can never be removed on its own",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A map stays registered until its handle is disposed. Without the handle the map, its bindings and everything resolved or injected from them, can only be removed by disposing the whole layer. Keep the handle and dispose it when the map is no longer needed.");

        public static readonly DiagnosticDescriptor MapHandleNotDisposedRule = new(
            id: MapHandleNotDisposedId,
            title: "Map handle is never disposed",
            messageFormat: "Map handle '{0}' is never disposed and is not handed off; dispose it or declare it with using",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: "A map handle stored in a local is neither disposed nor returned, stored, passed on or captured. The map stays registered until its layer is disposed.");

        public static readonly DiagnosticDescriptor FallbackResolverHandleDiscardedRule = new(
            id: FallbackResolverHandleDiscardedId,
            title: "Fallback resolver handle is discarded",
            messageFormat: "The handle returned by 'RegisterFallbackResolver' for '{0}' is not kept, so the fallback resolver can never be unregistered on its own",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A fallback resolver stays registered until its handle is disposed. Without the handle it, and every instance resolved through it, can only be released by clearing the root layer, and no other fallback resolver can be registered. Keep the handle and dispose it when the fallback resolver is no longer needed.");

        public static readonly DiagnosticDescriptor FallbackResolverHandleNotDisposedRule = new(
            id: FallbackResolverHandleNotDisposedId,
            title: "Fallback resolver handle is never disposed",
            messageFormat: "Fallback resolver handle '{0}' is never disposed and is not handed off; dispose it or declare it with using",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: "A fallback resolver handle stored in a local is neither disposed nor returned, stored, passed on or captured. The fallback resolver stays registered until the root layer is cleared.");

        public static readonly DiagnosticDescriptor InjectionHandleDiscardedRule = new(
            id: InjectionHandleDiscardedId,
            title: "Injection handle is discarded",
            messageFormat: "The handle returned by '{1}' for '{0}' is not kept, so the injection can never be released",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "An injected object stays registered with the injector until its handle is disposed. Only then are its fields cleared, its transient instances disposed and its pooled instances returned to their pool. A deferred injection that is still pending can only be cancelled by disposing its handle. Keep the handle and dispose it when the object is done, e.g. in OnDestroy.");

        public static readonly DiagnosticDescriptor InjectionHandleNotDisposedRule = new(
            id: InjectionHandleNotDisposedId,
            title: "Injection handle is never disposed",
            messageFormat: "Injection handle '{0}' is never disposed and is not handed off; dispose it or declare it with using",
            category: HandleCategory,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: "An injection handle (from Inject or DeferInjection) stored in a local is neither disposed nor returned, stored, passed on or captured. The injected object stays registered with the injector, so its transient instances are not disposed and its pooled instances are not returned to their pool, and a pending deferred injection can't be cancelled.");

        public static readonly DiagnosticDescriptor InjectionTargetHasNoInjectFieldsRule = new(
            id: InjectionTargetHasNoInjectFieldsId,
            title: "Injection target has no [Inject] fields",
            messageFormat: "'{0}' has no [Inject] fields, injecting it always throws an InvalidInjectionTargetException",
            category: InjectionCategory,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "The object passed to Inject has no [Inject] fields and can't be a derived type that has them: it is created right there, its type is sealed, or its type is private or internal and no derived type in this assembly declares [Inject] fields. Add an [Inject] field or remove the Inject call. Fields marked with a legacy inject attribute listed in bis.legacy_inject_attributes count as [Inject] fields.");

        public static readonly DiagnosticDescriptor InjectionTargetMayHaveNoInjectFieldsRule = new(
            id: InjectionTargetMayHaveNoInjectFieldsId,
            title: "Injection target type has no [Inject] fields",
            messageFormat: "'{0}' has no [Inject] fields, injecting only works when the object is a derived type that has them{1}",
            category: InjectionCategory,
            defaultSeverity: DiagnosticSeverity.Info,
            isEnabledByDefault: true,
            description: "The declared type of the object passed to Inject has no [Inject] fields. That is fine when the object at runtime is a derived type that declares them, otherwise Inject throws an InvalidInjectionTargetException. Fields marked with a legacy inject attribute listed in bis.legacy_inject_attributes count as [Inject] fields.");

        public static readonly DiagnosticDescriptor InjectFieldShouldBeReadonlyRule = new(
            id: InjectFieldShouldBeReadonlyId,
            title: "Injected fields should be readonly",
            messageFormat: "'{0}' is an [{1}] field, make it readonly",
            category: InjectionCategory,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "Fields marked [Inject] are only set by the injector, which can set readonly fields. Making them readonly lets the compiler reject any other write to them. With bis.legacy_inject_attributes_apply_rules = true, fields marked with a legacy inject attribute listed in bis.legacy_inject_attributes are checked as well.");
    }
}
