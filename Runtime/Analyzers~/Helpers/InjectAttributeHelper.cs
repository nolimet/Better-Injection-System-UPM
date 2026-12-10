using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BetterInjectionSystem.Analyzers.Helpers
{
    /// <summary>
    /// Finds the <see cref="InjectAttributes" /> of a compilation: <c>[Inject]</c>, plus the legacy inject attributes configured for the
    /// file being analyzed. The fallback resolver's <c>LegacyInjectAttributes</c> are only known at runtime, so the project lists the same
    /// attributes in its <c>.editorconfig</c> or <c>.globalconfig</c>:
    /// <code>
    /// bis.legacy_inject_attributes = Zenject.InjectAttribute, OldSystem.InjectAttribute
    /// bis.legacy_inject_attributes_apply_rules = true
    /// </code>
    /// </summary>
    internal sealed class InjectAttributeHelper
    {
        public const string MetadataName = "BetterInjectionSystem.Attributes.InjectAttribute";

        /// <summary>Metadata names (<c>Namespace.Outer+Nested</c>) of the legacy inject attributes, separated by commas or semicolons.</summary>
        public const string LegacyAttributesOption = "bis.legacy_inject_attributes";

        /// <summary><c>true</c> checks the legacy inject fields with the rules for <c>[Inject]</c> fields as well (BIS003, BIS012).</summary>
        public const string LegacyApplyRulesOption = "bis.legacy_inject_attributes_apply_rules";

        private static readonly char[] Separators = { ',', ';' };

        private readonly Compilation _compilation;
        private readonly INamedTypeSymbol _injectAttribute;
        private readonly AnalyzerConfigOptionsProvider _options;

        // Every file of a project usually has the same options, so the names are resolved once per distinct value.
        private readonly ConcurrentDictionary<(string Attributes, string ApplyRules), InjectAttributes> _cache = new();

        private InjectAttributeHelper(Compilation compilation, INamedTypeSymbol injectAttribute, AnalyzerConfigOptionsProvider options)
        {
            _compilation = compilation;
            _injectAttribute = injectAttribute;
            _options = options;
        }

        /// <summary><c>null</c> when the compilation doesn't reference the injection system, nothing can be injected then.</summary>
        public static InjectAttributeHelper? Create(Compilation compilation, AnalyzerOptions options)
        {
            var injectAttribute = compilation.GetTypeByMetadataName(MetadataName);
            return injectAttribute is null ? null : new InjectAttributeHelper(compilation, injectAttribute, options.AnalyzerConfigOptionsProvider);
        }

        /// <summary>
        /// The attributes configured for <paramref name="tree" />: its <c>.editorconfig</c> sections and global config, the project's global
        /// config alone when <paramref name="tree" /> is <c>null</c>.
        /// </summary>
        public InjectAttributes For(SyntaxTree? tree)
        {
            var attributes = Read(tree, LegacyAttributesOption);
            var applyRules = Read(tree, LegacyApplyRulesOption);
            if (attributes.Length == 0) applyRules = string.Empty;

            return _cache.GetOrAdd((attributes, applyRules), key => new InjectAttributes(_injectAttribute, Resolve(key.Attributes),
                string.Equals(key.ApplyRules.Trim(), "true", StringComparison.OrdinalIgnoreCase)));
        }

        private string Read(SyntaxTree? tree, string key)
        {
            if (tree != null && _options.GetOptions(tree).TryGetValue(key, out var value)) return value;
            return _options.GlobalOptions.TryGetValue(key, out value) ? value : string.Empty;
        }

        /// <summary>Names that are not found (a typo, an assembly this project doesn't reference, two types with that name) are left out.</summary>
        private ImmutableArray<INamedTypeSymbol> Resolve(string names)
        {
            var result = ImmutableArray.CreateBuilder<INamedTypeSymbol>();
            foreach (var part in names.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                var name = part.Trim();
                if (name.StartsWith("global::", StringComparison.Ordinal)) name = name.Substring("global::".Length);
                if (name.Length == 0) continue;

                var type = _compilation.GetTypeByMetadataName(name);
                if (type != null && !SymbolEqualityComparer.Default.Equals(type, _injectAttribute) && !Contains(result, type)) result.Add(type);
            }

            return result.ToImmutable();
        }

        private static bool Contains(ImmutableArray<INamedTypeSymbol>.Builder types, INamedTypeSymbol type)
        {
            foreach (var candidate in types)
                if (SymbolEqualityComparer.Default.Equals(candidate, type))
                    return true;

            return false;
        }
    }

    /// <summary>The attributes that mark a field the injector sets, as configured for one file.</summary>
    internal sealed class InjectAttributes
    {
        private readonly INamedTypeSymbol _injectAttribute;

        public InjectAttributes(INamedTypeSymbol injectAttribute, ImmutableArray<INamedTypeSymbol> legacyAttributes, bool applyRulesToLegacy)
        {
            _injectAttribute = injectAttribute;
            LegacyAttributes = legacyAttributes;
            ApplyRulesToLegacy = applyRulesToLegacy;
        }

        /// <summary>The configured legacy inject attributes that exist in the compilation.</summary>
        public ImmutableArray<INamedTypeSymbol> LegacyAttributes { get; }

        /// <summary>Whether the <c>[Inject]</c> field rules (BIS003, BIS012) check the legacy inject fields too.</summary>
        public bool ApplyRulesToLegacy { get; }

        /// <summary>
        /// The attribute that makes the injector set <paramref name="field" />: <c>[Inject]</c>, else the first legacy attribute it is marked with
        /// (or with an attribute derived from it, the injector finds those too). <c>null</c> when it is marked with neither.
        /// </summary>
        public INamedTypeSymbol? GetInjectAttribute(IFieldSymbol field)
        {
            var attributes = field.OriginalDefinition.GetAttributes();
            foreach (var attribute in attributes)
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, _injectAttribute))
                    return _injectAttribute;

            if (LegacyAttributes.IsEmpty) return null;

            foreach (var attribute in attributes)
                for (var current = attribute.AttributeClass; current != null; current = current.BaseType)
                    foreach (var legacy in LegacyAttributes)
                        if (SymbolEqualityComparer.Default.Equals(current, legacy))
                            return attribute.AttributeClass;

            return null;
        }

        /// <summary>Marked <c>[Inject]</c> or with a legacy inject attribute: the injector sets it (while the fallback resolver is registered).</summary>
        public bool IsInjected(IFieldSymbol field) => GetInjectAttribute(field) != null;

        /// <summary>
        /// The attribute, as written on the field (<c>Inject</c>, <c>OldInject</c>), when the <c>[Inject]</c> field rules check
        /// <paramref name="field" />: always for <c>[Inject]</c>, for a legacy attribute only with <see cref="ApplyRulesToLegacy" />.
        /// </summary>
        public string? GetCheckedAttributeName(IFieldSymbol field)
        {
            var attribute = GetInjectAttribute(field);
            if (attribute is null) return null;
            if (!ApplyRulesToLegacy && !SymbolEqualityComparer.Default.Equals(attribute, _injectAttribute)) return null;

            const string suffix = "Attribute";
            var name = attribute.Name;
            return name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal) ? name.Substring(0, name.Length - suffix.Length) : name;
        }

        /// <summary>True when <paramref name="type" /> itself declares an injected instance field, inherited ones are not checked.</summary>
        public bool DeclaresInjectedField(INamedTypeSymbol type)
        {
            foreach (var member in type.GetMembers())
                if (member is IFieldSymbol { IsStatic: false } field && IsInjected(field))
                    return true;

            return false;
        }

        /// <summary>Whether <paramref name="assembly" /> can declare injected fields: it is, or references, an assembly of one of the attributes.</summary>
        public bool CanDeclareInjectedFields(IAssemblySymbol assembly)
        {
            if (CanUse(assembly, _injectAttribute.ContainingAssembly)) return true;

            foreach (var legacy in LegacyAttributes)
                if (CanUse(assembly, legacy.ContainingAssembly))
                    return true;

            return false;
        }

        private static bool CanUse(IAssemblySymbol assembly, IAssemblySymbol attributeAssembly)
        {
            var attributeAssemblyName = attributeAssembly.Identity.Name;
            if (assembly.Identity.Name == attributeAssemblyName) return true;

            foreach (var module in assembly.Modules)
                foreach (var reference in module.ReferencedAssemblies)
                    if (reference.Name == attributeAssemblyName)
                        return true;

            return false;
        }
    }
}
