using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._09_Scene_Layer
{
    // Place one in every scene. It runs before the other scripts, so the layer exists before anyone looks it up.
    [DefaultExecutionOrder(-1000)]
    public class SceneInstaller : MonoBehaviour, IInjectionMap
    {
        public const string LayerName = "Scene";

        private IInjectionLayerHandle _sceneLayer;
        private IInjectionMapHandle _mapHandle;

        private void Awake()
        {
            _sceneLayer = InjectionLayerManager.AddLayer(InjectionLayerManager.GetRootLayer(), LayerName);

            // A map can be any object, registering an instance lets the map use its own (serialized) fields
            _mapHandle = Injector.RegisterMap(this, _sceneLayer);
        }

        public void Construct(DiContainer container)
        {
            container.Bind<ScoreService>().AsSingleton();
        }

        public void Deconstruct() { }

        private void OnDestroy()
        {
            // Unloading the scene destroys the installer, which removes the map and the layer.
            // The next scene starts with a fresh layer, and so a fresh ScoreService.
            _mapHandle.Dispose();
            _sceneLayer.Dispose();
        }
    }
}
