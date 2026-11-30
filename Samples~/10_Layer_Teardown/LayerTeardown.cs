using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._10_Layer_Teardown
{
    public class LayerTeardown : MonoBehaviour
    {
        private const string LayerName = "Level";

        [Inject] private readonly MyInjectableObject _injectedObject;

        private IInjectedObjectHandle _injectionHandle;

        private void Start()
        {
            var layer = InjectionLayerManager.AddLayer(InjectionLayerManager.GetRootLayer(), LayerName);
            // Disposing an already extinguished handle does nothing, so these are safe to dispose after the layer is gone
            using var mapHandle = Injector.RegisterMap<LevelMap>(layer);
            using var resolveHandle = Injector.ResolveHandle<MyInjectableObject>(layer);
            _injectionHandle = Injector.Inject(this, layer);

            Debug.Log($"Before: field is set: {_injectedObject != null}, layer can be found: {InjectionLayerManager.TryGetLayer(LayerName, out _)}");

            // One call unwinds everything that was registered, resolved and injected through the layer
            layer.Dispose();

            Debug.Log($"After: field is set: {_injectedObject != null}, layer can be found: {InjectionLayerManager.TryGetLayer(LayerName, out _)}");
            Debug.Log($"Layer handle extinguished: {layer.IsExtinguished}");
            Debug.Log($"Map handle extinguished: {mapHandle.IsExtinguished}");
            Debug.Log($"Resolve handle extinguished: {resolveHandle.IsExtinguished}");
        }

        private void OnDestroy()
        {
            _injectionHandle.Dispose();
        }
    }
}
