using JetBrains.Annotations;

namespace BetterInjectionSystem.Interfaces
{
    public interface IInjectionMap
    {
        /// <summary>
        /// Called to initialize and configure dependencies for a given dependency injection container.
        /// This method is responsible for binding types and instances to the container.
        /// </summary>
        /// <param name="container">The dependency injection container used to manage and resolve dependencies.</param>
        void Construct([NotNull] DiContainer container);

        /// <summary>
        /// Called to dismantle or release resources associated with the injection map.
        /// This should be implemented to clean up any resources or references to ensure proper disposal.
        /// </summary>
        void Deconstruct();
    }
}
