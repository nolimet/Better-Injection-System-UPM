using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._12_Composing_Maps
{
    public class ComposingMapsUsage : MonoBehaviour
    {
        [SerializeField] private bool _muted;

        private IInjectionMapHandle _mapHandle;

        private void Start()
        {
            var root = InjectionLayerManager.GetRootLayer();
            _mapHandle = Injector.RegisterMap(new GameMap(root, _muted), root);

            Debug.Log($"IAudioPlayer can be resolved: {Injector.LayerContainsType<IAudioPlayer>(root)}");
            Debug.Log($"IVolumeControl can be resolved: {Injector.LayerContainsType<IVolumeControl>(root)}"); // False, excluded with Except
            Debug.Log($"AudioPlayer can be resolved: {Injector.LayerContainsType<AudioPlayer>(root)}");       // The bound type itself always is, unless muted
            Debug.Log($"InputReader can be resolved: {Injector.LayerContainsType<InputReader>(root)}");

            using var audio = Injector.ResolveHandle<IAudioPlayer>(root);
            audio.GetInstance().Play("theme.ogg");
        }

        private void OnDestroy()
        {
            _mapHandle.Dispose();
        }
    }
}
