using System;
using System.Collections.Generic;
using System.Reflection;

namespace BetterInjectionSystem.Helpers
{
    public static class TypeHelper
    {
        public static IEnumerable<FieldInfo> GetAllFields(this Type type)
        {
            const BindingFlags flags = BindingFlags.Instance |
                                       BindingFlags.Public |
                                       BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly;

            var currentType = type;
            while (currentType != null && currentType != typeof(object))
            {
                var fields = currentType.GetFields(flags);
                for (var i = 0; i < fields.Length; i++)
                    yield return fields[i];
                currentType = currentType.BaseType;
            }
        }

        /// <summary>
        /// Whether <paramref name="type"/> comes from the .NET SDK (the base class library): an assembly named <c>mscorlib</c>,
        /// <c>netstandard</c> or <c>System</c>, or starting with <c>System.</c> or <c>Microsoft.</c>. A constructed generic type such as
        /// <c>IEquatable&lt;Foo&gt;</c> counts as its definition's assembly.
        /// </summary>
        internal static bool IsDotNetSdkType(this Type type)
        {
            var name = type.Assembly.GetName().Name;
            return name == "mscorlib" || name == "netstandard" || name == "System" ||
                   name.StartsWith("System.", StringComparison.Ordinal) || name.StartsWith("Microsoft.", StringComparison.Ordinal);
        }

        /// <summary>
        /// Whether <paramref name="type"/> comes from the .NET SDK (<see cref="IsDotNetSdkType"/>) or from Unity: an assembly named
        /// <c>UnityEngine</c> or <c>UnityEditor</c>, or starting with <c>UnityEngine.</c>, <c>UnityEditor.</c> or <c>Unity.</c>.
        /// </summary>
        internal static bool IsFrameworkType(this Type type)
        {
            if (type.IsDotNetSdkType()) return true;

            var name = type.Assembly.GetName().Name;
            return name == "UnityEngine" || name == "UnityEditor" ||
                   name.StartsWith("UnityEngine.", StringComparison.Ordinal) || name.StartsWith("UnityEditor.", StringComparison.Ordinal) ||
                   name.StartsWith("Unity.", StringComparison.Ordinal);
        }

        /// <summary>The name of <paramref name="type"/> as written in C#, with its namespace and generic arguments, for messages: <c>Game.Maps.PoolMap&lt;Game.Enemy&gt;</c>.</summary>
        internal static string GetDisplayName(this Type type)
        {
            if (!type.IsGenericType) return type.FullName ?? type.Name;

            var definition = type.GetGenericTypeDefinition().FullName ?? type.Name;
            var tick = definition.IndexOf('`');
            if (tick >= 0) definition = definition[..tick];

            var arguments = type.GetGenericArguments();
            var names = new string[arguments.Length];
            for (var i = 0; i < arguments.Length; i++) names[i] = arguments[i].GetDisplayName();

            return $"{definition}<{string.Join(", ", names)}>";
        }

        public static IEnumerable<Type> GetBaseTypes(this Type type)
        {
            var currentType = type.BaseType;
            while (currentType != null && currentType != typeof(object))
            {
                yield return currentType;
                currentType = currentType.BaseType;
            }
        }
    }
}
