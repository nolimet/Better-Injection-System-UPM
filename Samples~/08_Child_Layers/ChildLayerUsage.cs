using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._08_Child_Layers
{
    public class ChildLayerUsage : MonoBehaviour
    {
        private IInjectionLayerHandle _parentLayer;
        private IInjectionMapHandle _parentMap;
        private IInjectionMapHandle _childMap;
        private IInjectedObjectHandle _parentInjection;
        private IInjectedObjectHandle _childInjection;

        private void Start()
        {
            _parentLayer = InjectionLayerManager.AddLayer(InjectionLayerManager.GetRootLayer());
            var childLayer = InjectionLayerManager.AddLayer(_parentLayer);

            _parentMap = Injector.RegisterMap<ParentGreeterMap>(_parentLayer);
            _childMap = Injector.RegisterMap<ChildGreeterMap>(childLayer);

            var parentGreeting = new Greeting();
            var childGreeting = new Greeting();
            _parentInjection = Injector.Inject(parentGreeting, _parentLayer);
            _childInjection = Injector.Inject(childGreeting, childLayer);

            // The child layer uses its own IGreeter, but still shares the GreetingCounter of the parent layer
            Debug.Log(parentGreeting.Say("Alice")); // Good day, Alice. (greeting 1)
            Debug.Log(childGreeting.Say("Bob"));    // Hey Bob! (greeting 2)
        }

        private void OnDestroy()
        {
            _parentInjection.Dispose();
            _childInjection.Dispose();

            _childMap.Dispose();
            _parentMap.Dispose();

            // Releases the child layer as well
            _parentLayer.Dispose();
        }
    }
}
