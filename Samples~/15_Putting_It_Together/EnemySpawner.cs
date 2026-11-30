using System.Collections;
using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._15_Putting_It_Together
{
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private float _spawnInterval = 0.5f;
        [SerializeField] private float _maxEnemyLifetime = 2f;

        [Inject] private readonly LevelScore _score;

        private IInjectionLayerHandle _levelLayer;
        private IInjectedObjectHandle _injectionHandle;

        private void Start()
        {
            if (!InjectionLayerManager.TryGetLayer(LevelInstaller.LayerName, out _levelLayer))
            {
                Debug.LogError($"No '{LevelInstaller.LayerName}' layer, add a {nameof(LevelInstaller)} to the scene");
                return;
            }

            _injectionHandle = Injector.Inject(this, _levelLayer);

            StartCoroutine(Spawn());
        }

        private IEnumerator Spawn()
        {
            while (_score.Score < 1000)
            {
                StartCoroutine(Fight());
                yield return new WaitForSeconds(_spawnInterval);
            }

            Debug.Log("Level complete!");
        }

        private IEnumerator Fight()
        {
            // Every enemy comes from the pool of the level, once defeated it goes back to be spawned again
            using var enemy = Injector.ResolveHandle<Enemy>(_levelLayer);
            yield return new WaitForSeconds(Random.Range(0.5f, _maxEnemyLifetime));
            enemy.GetInstance().Kill();
        }

        private void OnDestroy()
        {
            _injectionHandle?.Dispose();
        }
    }
}
