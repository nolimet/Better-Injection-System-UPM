using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Exceptions;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._14_Cyclic_Dependency
{
    public class Chicken
    {
        [Inject] private readonly Egg _egg;

        public Egg Egg => _egg;
    }

    public class Egg
    {
        [Inject] private readonly Chicken _chicken;

        public Chicken Chicken => _chicken;
    }

    public class CyclicDependencyMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<Chicken>().AsSingleton();
            container.Bind<Egg>().AsSingleton();
        }

        public void Deconstruct() { }
    }

    public class CyclicDependency : MonoBehaviour
    {
        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            var root = InjectionLayerManager.GetRootLayer();
            _mapHandle = Injector.RegisterMap<CyclicDependencyMap>(root);

            // Chicken -> Egg -> Chicken. The [Inject] fields are checked before anything is injected,
            // even though both types are bound
            try
            {
                using var handle = Injector.Inject(new Chicken(), root);
            }
            catch (CyclicDependencyException e)
            {
                Debug.Log($"Injection rejected: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
