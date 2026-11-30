using System;
using System.Collections.Generic;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._17_Fallback_Resolver
{
    // Stands in for the old injection system that is being replaced: a plain service locator with its own registrations
    public class OldServiceLocator
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public event Action<object> ServiceRemoved;

        public void Register<T>(T service) where T : class => _services[typeof(T)] = service;

        public bool Contains(Type type) => _services.ContainsKey(type);

        public object Get(Type type) => _services[type];

        public void Remove<T>()
        {
            if (!_services.TryGetValue(typeof(T), out var service)) return;

            _services.Remove(typeof(T));
            ServiceRemoved?.Invoke(service);
        }
    }

    // Plugs the old locator into the injector: everything no layer binds is looked up in the old locator
    public class LegacyBridge : IFallbackResolver
    {
        private readonly OldServiceLocator _locator;

        public event Action<object> ForceReleased;

        public LegacyBridge(OldServiceLocator locator)
        {
            _locator = locator;

            // The old system can drop a service on its own, the injector then clears every field holding it
            _locator.ServiceRemoved += service => ForceReleased?.Invoke(service);
        }

        public bool CanResolve(Type type) => _locator.Contains(type);

        public object Resolve(Type type) => _locator.Get(type);

        // The old locator owns its services, so there is nothing to clean up. A reference counting system would decrement here.
        public void Release(Type type, object instance) => Debug.Log($"Released {instance.GetType().Name} back to the old locator");
    }
}
