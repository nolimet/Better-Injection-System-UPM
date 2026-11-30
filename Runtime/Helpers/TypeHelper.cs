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
