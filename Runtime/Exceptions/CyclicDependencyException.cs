using System;

namespace BetterInjectionSystem.Exceptions
{
    public class CyclicDependencyException : Exception
    {
        public CyclicDependencyException(string message) : base(message) { }
        public CyclicDependencyException(Type type) : base($"Cyclic dependency detected for type {type.FullName}") { }
    }
}
