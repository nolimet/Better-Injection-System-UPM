using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._15_Putting_It_Together
{
    // Registers the application wide services on the root layer, before any level is set up
    [DefaultExecutionOrder(-2000)]
    public class AppInstaller : MonoBehaviour, IInjectionMap
    {
        private IInjectionMapHandle _mapHandle;

        private void Awake()
        {
            _mapHandle = Injector.RegisterMap(this, InjectionLayerManager.GetRootLayer());
        }

        public void Construct(DiContainer container)
        {
            // Loaded during startup instead of halfway through the first level
            container.Bind<SoundEffects>().AsSingleton().NonLazy();
        }

        public void Deconstruct() { }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
