using System.Collections;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._06_Pooling
{
    public class PoolingUsage : MonoBehaviour
    {
        [SerializeField] private float _fireInterval = 0.25f;
        [SerializeField] private float _bulletLifetime = 1f;

        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            _mapHandle = Injector.RegisterMap<PoolingMap>(InjectionLayerManager.GetRootLayer());
            Debug.Log($"Bullets created by the warmup: {Bullet.Created}");

            StartCoroutine(Fire());
        }

        private IEnumerator Fire()
        {
            // Keeps firing until the component is disabled or destroyed
            while (enabled)
            {
                StartCoroutine(Fly());
                yield return new WaitForSeconds(_fireInterval);
            }
        }

        private IEnumerator Fly()
        {
            // Resolving a pooled binding rents an instance from the pool. The handle is disposed when the coroutine ends,
            // which returns the instance to the pool, so the next resolve reuses it
            using var handle = Injector.ResolveHandle<Bullet>(InjectionLayerManager.GetRootLayer());
            var bullet = handle.GetInstance();
            bullet.TimesFired++;
            Debug.Log($"Bullet #{bullet.Number} fired {bullet.TimesFired} time(s), bullets created in total: {Bullet.Created}");

            yield return new WaitForSeconds(_bulletLifetime);
        }

        private void OnDestroy()
        {
            // Removing the map also releases the handles of the bullets that are still flying
            _mapHandle.Dispose();
        }
    }
}
