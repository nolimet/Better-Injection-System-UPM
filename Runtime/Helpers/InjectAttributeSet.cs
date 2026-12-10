using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Helpers
{
    /// <summary>
    /// The attributes that mark a field to inject: always <see cref="InjectAttribute"/>, and while a fallback resolver is registered also the
    /// <see cref="IFallbackResolver.LegacyInjectAttributes"/> of its old injection system.
    /// </summary>
    internal sealed class InjectAttributeSet
    {
        /// <summary>Only <see cref="InjectAttribute"/>, used while no fallback resolver is registered.</summary>
        public static readonly InjectAttributeSet Default = new(Array.Empty<Type>());

        /// <summary>The legacy attributes, without duplicates. Empty for <see cref="Default"/>.</summary>
        [NotNull] public IReadOnlyList<Type> LegacyAttributes { get; }

        public bool HasLegacyAttributes => LegacyAttributes.Count > 0;

        private InjectAttributeSet(Type[] legacyAttributes) => LegacyAttributes = legacyAttributes;

        /// <summary>Validates and copies the legacy attributes of <paramref name="resolver"/>, reading the property once.</summary>
        /// <exception cref="ArgumentException">Thrown when the list is <c>null</c>, or contains <c>null</c> or a type that is not an attribute.</exception>
        [NotNull]
        public static InjectAttributeSet FromResolver([NotNull] IFallbackResolver resolver)
        {
            var resolverName = resolver.GetType().FullName;
            var legacyAttributes = resolver.LegacyInjectAttributes ??
                                   throw new ArgumentException($"{resolverName}.{nameof(IFallbackResolver.LegacyInjectAttributes)} returned null, return an empty list when there are none",
                                       nameof(resolver));

            var types = new List<Type>();
            foreach (var type in legacyAttributes)
            {
                if (type == null)
                    throw new ArgumentException($"{resolverName}.{nameof(IFallbackResolver.LegacyInjectAttributes)} contains null", nameof(resolver));
                if (!typeof(Attribute).IsAssignableFrom(type))
                    throw new ArgumentException($"{resolverName}.{nameof(IFallbackResolver.LegacyInjectAttributes)} contains {type.FullName}, which is not an attribute",
                        nameof(resolver));

                //[Inject] always counts already
                if (type != typeof(InjectAttribute) && !types.Contains(type)) types.Add(type);
            }

            return types.Count == 0 ? Default : new InjectAttributeSet(types.ToArray());
        }

        /// <summary>Whether <paramref name="field"/> is marked with <see cref="InjectAttribute"/> or one of the legacy attributes.</summary>
        public bool IsInjectable([NotNull] FieldInfo field) => Attribute.IsDefined(field, typeof(InjectAttribute)) || GetLegacyAttribute(field) != null;

        /// <summary>
        /// The legacy attribute that makes <paramref name="field"/> injectable, the first one in the list it is marked with.
        /// <c>null</c> when it is marked <see cref="InjectAttribute"/> (that always takes precedence) or with none of them.
        /// </summary>
        [CanBeNull]
        public Type GetLegacyAttribute([NotNull] FieldInfo field)
        {
            if (!HasLegacyAttributes || Attribute.IsDefined(field, typeof(InjectAttribute))) return null;
            return LegacyAttributes.FirstOrDefault(attribute => Attribute.IsDefined(field, attribute));
        }
    }
}
