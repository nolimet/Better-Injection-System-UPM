using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._04_Factory_Usage
{
    public class FactoryUsage : MonoBehaviour
    {
        private IInjectionMapHandle _mapHandle;
        private IInjectionLayerHandle _rootLayer;

        private void Awake()
        {
            _rootLayer = InjectionLayerManager.GetRootLayer();
            _mapHandle = Injector.RegisterMap<FactoryInjectionMap>(_rootLayer);
        }

        private void Update()
        {
            using var handle = Injector.ResolveHandle<MyInjectableObject>(_rootLayer);
            var instance = handle.GetInstance();
            Debug.Log(instance.MyValue);
        }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
