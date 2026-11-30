using System;

namespace BetterInjectionSystem.Exceptions
{
    public class InvalidBindingException : Exception
    {
        public InvalidBindingException(string message) : base(message) { }
    }
}
