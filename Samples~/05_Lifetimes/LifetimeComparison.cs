using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._05_Lifetimes
{
    public class LifetimeComparison : MonoBehaviour
    {
        private IInjectionLayerHandle _layer;
        private IInjectionLayerHandle _childLayer;
        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            // The map lives on one layer, the child layer can resolve everything from it as well
            _layer = InjectionLayerManager.AddLayer(InjectionLayerManager.GetRootLayer());
            _childLayer = InjectionLayerManager.AddLayer(_layer);
            _mapHandle = Injector.RegisterMap<LifetimeMap>(_layer);

            LogInstances<SingletonObject>();
            LogInstances<TransientObject>();
            LogInstances<CachedObject>();
        }

        // Expected: SingletonObject #1, #1, #1 / TransientObject #1, #2, #3 / CachedObject #1, #1, #2
        private void LogInstances<T>() where T : class, ICountedObject
        {
            using var first = Injector.ResolveHandle<T>(_layer);
            using var second = Injector.ResolveHandle<T>(_layer);
            using var fromChild = Injector.ResolveHandle<T>(_childLayer);

            Debug.Log($"{typeof(T).Name}: layer #{first.GetInstance().Number}, layer again #{second.GetInstance().Number}, child layer #{fromChild.GetInstance().Number}");
        }

        private void OnDestroy()
        {
            _mapHandle.Dispose();

            // Disposing the layer disposes its child layer as well
            _layer.Dispose();
        }
    }
}
