using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;
using BetterInjectionSystem.Samples.Unity._00_Shared.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._13_All_Or_Nothing
{
    // Binds MyInjectableObject only, so every other [Inject] type below is missing
    public class PartialMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<MyInjectableObject>().AsSingleton();
        }

        public void Deconstruct() { }
    }

    public class PartiallyBound
    {
        [Inject] private readonly MyInjectableObject _bound; // PartialMap binds this one
        [Inject] private readonly IInjectableInterface _notBound; // But not this one

        public bool BoundIsSet => _bound != null;
        public bool NotBoundIsSet => _notBound != null;
    }

    public class NothingBound
    {
        [Inject] private readonly IInjectableInterface _first;
        [Inject] private readonly AliasInjectableObject _second;

        public bool IsSet => _first != null && _second != null;
    }

    public class AllOrNothing : MonoBehaviour
    {
        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            var root = InjectionLayerManager.GetRootLayer();
            _mapHandle = Injector.RegisterMap<PartialMap>(root);

            // One missing binding fails the whole injection, no field is set, not even the bound one
            var target = new PartiallyBound();
            try
            {
                using var handle = Injector.Inject(target, root);
            }
            catch (InjectionFailedException e)
            {
                Debug.Log(e.Message);
                Debug.Log($"Bound field is set: {target.BoundIsSet}, not bound field is set: {target.NotBoundIsSet}"); // Both false
            }

            // Several missing bindings are reported together, one inner exception per field
            try
            {
                using var handle = Injector.Inject(new NothingBound(), root);
            }
            catch (InjectionFailedException e)
            {
                foreach (var inner in e.InnerExceptions) Debug.Log($"Missing binding: {inner.Field.Name} of type {inner.Field.FieldType.Name}");
            }

            // Resolving a type that is not bound fails right away, instead of handing out null
            try
            {
                using var handle = Injector.ResolveHandle<IInjectableInterface>(root);
            }
            catch (ResolveFailedException e)
            {
                Debug.Log($"Resolve failed: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
