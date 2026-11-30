using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._15_Putting_It_Together
{
    // Creates the level layer as a child of the root layer, so the level can use the application services as well
    [DefaultExecutionOrder(-1000)]
    public class LevelInstaller : MonoBehaviour, IInjectionMap
    {
        public const string LayerName = "Level";

        [SerializeField] private int _maxEnemies = 5;

        [Inject] private readonly SoundEffects _sounds;

        private LevelScore _score;
        private IInjectionLayerHandle _levelLayer;
        private IInjectionMapHandle _mapHandle;
        private IInjectedObjectHandle _injectionHandle;

        private void Awake()
        {
            var root = InjectionLayerManager.GetRootLayer();
            _levelLayer = InjectionLayerManager.AddLayer(root, LayerName);

            // The installer is injected itself first, so its factory can pass the sound effects on to every enemy
            _injectionHandle = Injector.Inject(this, root);
            _mapHandle = Injector.RegisterMap(this, _levelLayer);
        }

        public void Construct(DiContainer container)
        {
            _score = new LevelScore();
            container.Bind(_score).AsSingleton();

            container.Bind(() => new Enemy(_sounds, _score)).AsPooled(_maxEnemies, _maxEnemies).NonLazy();
        }

        public void Deconstruct() { }

        private void OnDestroy()
        {
            _injectionHandle.Dispose();
            _mapHandle.Dispose();

            // Ends the level: the score, the enemy pool and everything injected from the level layer is released
            _levelLayer.Dispose();
        }
    }
}
