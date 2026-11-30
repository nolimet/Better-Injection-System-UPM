namespace BetterInjectionSystem.Enums
{
    internal enum BindType
    {
        /// <summary>
        /// The value is not set. This means that the binding is incomplete
        /// </summary>
        Undefined,

        /// <summary>
        /// The same instance is always returned
        /// </summary>
        Singleton,

        /// <summary>
        /// A new instance is created each time it's requested
        /// </summary>
        Transient,

        /// <summary>
        /// A new instance is created for each layer
        /// </summary>
        Cached,

        /// <summary>
        /// Works similar to <see cref="Transient"/> but keeps a specified amount of instances in a pool
        /// </summary>
        Pooled,

        /// <summary>
        /// Resolved through the registered <see cref="Interfaces.IFallbackResolver"/>, which owns the lifetime of the instance
        /// </summary>
        Fallback
    }
}
