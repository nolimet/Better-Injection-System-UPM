using System;
using System.Reflection;

namespace BetterInjectionSystem.Exceptions
{
    public class ResolveFailedException : Exception
    {
        /// <summary>The field that could not be resolved, or <c>null</c> when a single type was resolved.</summary>
        public FieldInfo Field { get; }

        public ResolveFailedException(Type type) : base($"Could not resolve type {type.FullName}") { }

        public ResolveFailedException(FieldInfo fieldInfo) : base($"Could not resolve field {fieldInfo.Name} of type {fieldInfo.FieldType.FullName}") => Field = fieldInfo;
    }
}
