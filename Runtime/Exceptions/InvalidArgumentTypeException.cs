using System;

namespace BetterInjectionSystem.Exceptions
{
    public class InvalidArgumentTypeException : ArgumentException
    {
        public Type ExpectedType { get; }
        public Type ActualType { get; }

        public InvalidArgumentTypeException()
            : base("Invalid argument type.")
        {
        }

        public InvalidArgumentTypeException(string message)
            : base(message)
        {
        }

        public InvalidArgumentTypeException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public InvalidArgumentTypeException(string message, string paramName)
            : base(message, paramName)
        {
        }

        public InvalidArgumentTypeException(string message, string paramName, Exception innerException)
            : base(message, paramName, innerException)
        {
        }

        public InvalidArgumentTypeException(Type expectedType, Type actualType)
            : base($"Invalid argument type '{actualType?.FullName ?? "null"}'. Expected '{expectedType?.FullName ?? "null"}'.")
        {
            ExpectedType = expectedType;
            ActualType = actualType;
        }

        public InvalidArgumentTypeException(string paramName, Type expectedType, Type actualType)
            : base($"Argument '{paramName}' is of invalid type '{actualType?.FullName ?? "null"}'. Expected '{expectedType?.FullName ?? "null"}'.", paramName)
        {
            ExpectedType = expectedType;
            ActualType = actualType;
        }

        public InvalidArgumentTypeException(string paramName, Type expectedType, Type actualType, Exception innerException)
            : base($"Argument '{paramName}' is of invalid type '{actualType?.FullName ?? "null"}'. Expected '{expectedType?.FullName ?? "null"}'.", paramName, innerException)
        {
            ExpectedType = expectedType;
            ActualType = actualType;
        }
    }
}
