using System;
using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Exceptions
{
    public class ExtinguishedHandleException : Exception
    {
        internal ExtinguishedHandleException(Type type) : base($"Handle<{type.Name}> has been extinguished, please use a valid or new handle") { }

        internal static void ThrowIfExtinguished(IInjectionHandle handle)
        {
            if (handle == null) throw new ArgumentNullException(nameof(handle));
            if (handle.IsExtinguished) throw new ExtinguishedHandleException(handle.GetType());
        }
    }
}
