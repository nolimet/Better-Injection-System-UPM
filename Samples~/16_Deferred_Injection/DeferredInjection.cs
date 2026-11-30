using System.Collections;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._16_Deferred_Injection
{
    public class DeferredInjection : MonoBehaviour
    {
        [SerializeField] private float _loadingTime = 1f;

        private IInjectedObjectHandle _welcomeHandle;
        private IInjectedObjectHandle _offlineHandle;
        private IInjectionLayerHandle _offlineLayer;
        private IInjectionMapHandle _offlineMapHandle;
        private IInjectionMapHandle _mapHandle;

        private IEnumerator Start()
        {
            var root = InjectionLayerManager.GetRootLayer();

            // Nothing binds PlayerProfile yet, so the injection waits instead of throwing. The target is left untouched until then.
            var welcome = new WelcomeMessage();
            _welcomeHandle = Injector.DeferInjection(welcome, root, () => Debug.Log(welcome.Text));
            Debug.Log($"Loading the profile, welcome message is injected: {welcome.IsInjected}"); // False

            // Disposing the handle cancels a pending injection, its callback is never invoked
            var cancelled = new WelcomeMessage();
            Injector.DeferInjection(cancelled, root, () => Debug.Log("Never logged")).Dispose();

            // When completing the injection fails, onFailed is invoked instead of the callback.
            // The failure never escapes RegisterMap, and the target is still left untouched.
            _offlineLayer = InjectionLayerManager.AddLayer(root);
            var offline = new WelcomeMessage();
            _offlineHandle = Injector.DeferInjection(offline, _offlineLayer,
                () => Debug.Log("Never logged"),
                exception => Debug.Log($"Offline welcome message failed: {exception.Message}"));
            _offlineMapHandle = Injector.RegisterMap<BrokenProfileMap>(_offlineLayer);
            Debug.Log($"Offline handle is extinguished: {_offlineHandle.IsExtinguished}, injected: {offline.IsInjected}"); // True, false

            yield return new WaitForSeconds(_loadingTime);

            // The map that binds PlayerProfile completes the pending injection, the callback logs the welcome message.
            // The failed injection on the offline layer is not retried.
            _mapHandle = Injector.RegisterMap<ProfileMap>(root);
        }

        private void OnDestroy()
        {
            // Also cancels the injection when the object is destroyed before the profile is loaded
            _welcomeHandle.Dispose();
            _offlineHandle.Dispose();
            _offlineMapHandle.Dispose();
            _offlineLayer.Dispose();
            _mapHandle?.Dispose();
        }
    }
}
