using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._09_Scene_Layer
{
    public class Coin : MonoBehaviour
    {
        [SerializeField] private int _points = 10;

        [Inject] private readonly ScoreService _score;

        private IInjectedObjectHandle _injectionHandle;

        private void Start()
        {
            // Looked up by name, so the coin needs no reference to the map
            if (!InjectionLayerManager.TryGetLayer(SceneMap.LayerName, out var sceneLayer))
            {
                Debug.LogError($"No '{SceneMap.LayerName}' layer, add a {nameof(SceneMap)} to the scene");
                return;
            }

            _injectionHandle = Injector.Inject(this, sceneLayer);

            _score.Add(_points);
            Debug.Log($"{name} collected, score is now {_score.Score}");
        }

        private void OnDestroy()
        {
            _injectionHandle?.Dispose();
        }
    }
}
