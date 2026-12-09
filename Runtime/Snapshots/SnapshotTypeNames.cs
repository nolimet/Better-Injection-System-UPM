using System;
using System.Linq;
using JetBrains.Annotations;

namespace BetterInjectionSystem.Snapshots
{
    /// <summary>Readable type names for diagnostics: <c>List&lt;Enemy&gt;</c> instead of <c>List`1</c>.</summary>
    internal static class SnapshotTypeNames
    {
        /// <summary>The name without namespace, generic arguments written out. Nested types keep their declaring type (<c>Outer.Inner</c>).</summary>
        [NotNull]
        public static string Short([CanBeNull] Type type)
        {
            if (type == null) return "null";
            var name = type.IsNested && !type.IsGenericParameter ? $"{Short(type.DeclaringType)}.{StripArity(type.Name)}" : StripArity(type.Name);
            if (!type.IsGenericType) return name;

            //Arguments of the declaring type are part of the declaring type's name already
            var arguments = type.GetGenericArguments().Skip(type.IsNested ? type.DeclaringType?.GetGenericArguments().Length ?? 0 : 0).ToArray();
            return arguments.Length == 0 ? name : $"{name}<{string.Join(", ", arguments.Select(Short))}>";
        }

        /// <summary><see cref="Short"/> prefixed with the namespace.</summary>
        [NotNull]
        public static string Full([CanBeNull] Type type) => type?.Namespace == null ? Short(type) : $"{type.Namespace}.{Short(type)}";

        /// <summary>Whether <paramref name="text"/> occurs (ignoring case) in the short name, the full name or <see cref="Type.FullName"/>. An empty text matches everything.</summary>
        public static bool Matches([CanBeNull] Type type, [CanBeNull] string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return true;
            if (type == null) return false;

            text = text.Trim();
            return Full(type).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (type.FullName?.IndexOf(text, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;
        }

        private static string StripArity(string name)
        {
            var tick = name.IndexOf('`');
            return tick < 0 ? name : name.Substring(0, tick);
        }
    }
}
