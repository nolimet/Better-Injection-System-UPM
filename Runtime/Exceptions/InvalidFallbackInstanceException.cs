using System;

namespace BetterInjectionSystem.Exceptions
{
    /// <summary>
    /// Thrown when <see cref="Interfaces.IFallbackResolver.Resolve"/> returns <c>null</c>, or an instance that cannot be assigned to the requested type.
    /// </summary>
    public class InvalidFallbackInstanceException : Exception
    {
        /// <summary>The type the fallback resolver was asked for.</summary>
        public Type RequestedType { get; }

        /// <summary>The type of the returned instance, <c>null</c> when the fallback resolver returned <c>null</c>.</summary>
        public Type ActualType { get; }

        public InvalidFallbackInstanceException(Type requestedType, Type actualType)
            : base(actualType == null
                ? $"The fallback resolver returned null for {requestedType.FullName}"
                : $"The fallback resolver returned a {actualType.FullName}, which cannot be assigned to {requestedType.FullName}")
        {
            RequestedType = requestedType;
            ActualType = actualType;
        }
    }
}
