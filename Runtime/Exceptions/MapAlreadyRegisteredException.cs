using System;

namespace BetterInjectionSystem.Exceptions
{
    /// <summary>
    /// Thrown by <see cref="Injector.RegisterMap(Interfaces.IInjectionMap, Interfaces.IInjectionLayerHandle)"/> when the same map
    /// instance is registered again while its earlier registration is still alive, or from its own <c>Construct</c>.
    /// One instance would then be constructed twice and deconstructed by both handles. Dispose the earlier handle first, or
    /// register a new instance of the map.
    /// </summary>
    public class MapAlreadyRegisteredException : Exception
    {
        /// <summary>The type of the map that was registered twice.</summary>
        public Type MapType { get; }

        internal MapAlreadyRegisteredException(Type mapType, string message) : base(message) => MapType = mapType;
    }
}
