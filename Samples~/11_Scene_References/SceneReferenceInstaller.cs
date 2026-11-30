using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._11_Scene_References
{
    // Assign the references in the inspector, everything in the scene can then get them injected
    [DefaultExecutionOrder(-1000)]
    public class SceneReferenceInstaller : MonoBehaviour, IInjectionMap
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private GameConfig _config;

        private IInjectionMapHandle _mapHandle;

        private void Awake()
        {
            _mapHandle = Injector.RegisterMap(this, InjectionLayerManager.GetRootLayer());
        }

        public void Construct(DiContainer container)
        {
            // An existing instance is always bound as a singleton, every target gets this exact object
            container.Bind(_camera).AsSingleton();
            container.Bind(_config).AsSingleton();
        }

        public void Deconstruct() { }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
