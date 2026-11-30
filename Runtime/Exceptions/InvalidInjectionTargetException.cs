using System;

namespace BetterInjectionSystem.Exceptions
{
    public class InvalidInjectionTargetException : Exception
    {
        public InvalidInjectionTargetException(string message) : base(message) { }
    }
}
