using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._01_Hello_Injection
{
    public class MyFirstTarget : MonoBehaviour
    {
        [Inject] private readonly MyInjectableObject _injectObject;

        private IInjectedObjectHandle _injectionHandle;
        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            _mapHandle = Injector.RegisterMap<MyFirstMap>(InjectionLayerManager.GetRootLayer());
            _injectionHandle = Injector.Inject(this, InjectionLayerManager.GetRootLayer());

            Debug.Log(_injectObject.MyValue);
            Debug.Log(_injectObject.MySecondValue);
        }

        private void OnDestroy()
        {
            _injectionHandle.Dispose();
            _mapHandle.Dispose();
        }
    }
}
