#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BetterInjectionSystem.Helpers
{
    internal sealed class ObjectReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ObjectReferenceComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
