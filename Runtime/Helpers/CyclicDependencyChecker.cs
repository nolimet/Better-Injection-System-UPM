using System;
using System.Collections.Generic;
using System.Reflection;
using BetterInjectionSystem.Exceptions;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Helpers
{
    /// <summary>
    /// Follows the <c>[Inject]</c> fields of a type, and of the types they lead to, looking for a type that leads back to itself.
    /// <para>
    /// A field declared as an interface or abstract class says nothing about what is injected into it, so on its own the
    /// checker can only follow its declared type, which has no (interface) or only some (abstract class) of the fields.
    /// Pass a <c>resolveBoundType</c> function to follow such a field to the type a layer actually binds it to instead.
    /// </para>
    /// </summary>
    internal static class CyclicDependencyChecker
    {
        private const BindingFlags FieldBindingFlags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Throws a <see cref="CyclicDependencyException"/> naming the first type found that leads back to itself.</summary>
        /// <param name="type">The type to check.</param>
        /// <param name="resolveBoundType">Maps an interface or abstract field type to the type bound to it, or returns <c>null</c> when it isn't bound.</param>
        /// <param name="injectAttributes">The attributes that mark a field to inject, <c>null</c> for only <c>[Inject]</c>.</param>
        public static void ValidateForCyclicDependency([NotNull] Type type, [CanBeNull] Func<Type, Type> resolveBoundType = null, [CanBeNull] InjectAttributeSet injectAttributes = null)
        {
            var cyclicType = FindCyclicType(type, resolveBoundType, injectAttributes ?? InjectAttributeSet.Default);
            if (cyclicType != null) throw new CyclicDependencyException($"Cyclic dependency detected for type '{cyclicType.FullName}'.");
        }

        /// <inheritdoc cref="ValidateForCyclicDependency"/>
        /// <returns>Whether a type reachable from <paramref name="type"/> leads back to itself.</returns>
        public static bool HasCyclicDependency([NotNull] Type type, [CanBeNull] Func<Type, Type> resolveBoundType = null, [CanBeNull] InjectAttributeSet injectAttributes = null) =>
            FindCyclicType(type, resolveBoundType, injectAttributes ?? InjectAttributeSet.Default) != null;

        /// <summary>
        /// Whether one of the <c>[Inject]</c> fields reachable from <paramref name="type"/> is declared as an interface or abstract class,
        /// so a check without the bindings can miss a cycle that goes through it.
        /// </summary>
        /// <param name="type">The type to check.</param>
        /// <param name="injectAttributes">The attributes that mark a field to inject, <c>null</c> for only <c>[Inject]</c>.</param>
        public static bool DependsOnAbstractType([NotNull] Type type, [CanBeNull] InjectAttributeSet injectAttributes = null)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            injectAttributes ??= InjectAttributeSet.Default;

            var visited = new HashSet<Type>();
            var pending = new Stack<Type>();
            pending.Push(type);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (IsLeaf(current) || !visited.Add(current)) continue;

                foreach (var fieldType in GetDependencyTypes(current, injectAttributes))
                {
                    if (IsAbstract(fieldType)) return true;
                    pending.Push(fieldType);
                }
            }

            return false;
        }

        private static Type FindCyclicType(Type type, Func<Type, Type> resolveBoundType, InjectAttributeSet injectAttributes)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));

            return FindCyclicTypeRecursively(type, new HashSet<Type>(), new HashSet<Type>(), resolveBoundType, injectAttributes);
        }

        /// <summary>
        /// Depth first walk over the dependencies of <paramref name="current"/>. <paramref name="trail"/> holds the types on the path
        /// from the checked type to <paramref name="current"/>, one of them appearing again is a cycle. <paramref name="verified"/>
        /// holds the types already known to be free of cycles, so a shared dependency is only walked once.
        /// </summary>
        private static Type FindCyclicTypeRecursively(Type current, HashSet<Type> trail, HashSet<Type> verified, Func<Type, Type> resolveBoundType,
            InjectAttributeSet injectAttributes)
        {
            if (resolveBoundType != null && IsAbstract(current))
            {
                var boundType = resolveBoundType(current);
                if (boundType != null) current = boundType;
            }

            if (IsLeaf(current) || verified.Contains(current)) return null;
            if (!trail.Add(current)) return current;

            foreach (var fieldType in GetDependencyTypes(current, injectAttributes))
            {
                var cyclicType = FindCyclicTypeRecursively(fieldType, trail, verified, resolveBoundType, injectAttributes);
                if (cyclicType != null) return cyclicType;
            }

            trail.Remove(current);
            verified.Add(current);
            return null;
        }

        /// <summary>The declared types of the injectable fields (<c>[Inject]</c> or a legacy attribute) of <paramref name="type"/> and its base classes.</summary>
        private static IEnumerable<Type> GetDependencyTypes(Type type, InjectAttributeSet injectAttributes)
        {
            for (var currentType = type; currentType != null && currentType != typeof(object); currentType = currentType.BaseType)
                foreach (var field in currentType.GetFields(FieldBindingFlags))
                    if (injectAttributes.IsInjectable(field))
                        yield return field.FieldType;
        }

        /// <summary>Types that can never have <c>[Inject]</c> fields: primitives, enums and everything from the base class library.</summary>
        private static bool IsLeaf(Type type) =>
            type.IsPrimitive || type.IsEnum || type == typeof(string) || type.Assembly == typeof(object).Assembly;

        private static bool IsAbstract(Type type) => type.IsInterface || type.IsAbstract;
    }
}
