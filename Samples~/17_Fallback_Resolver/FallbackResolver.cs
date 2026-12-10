using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._17_Fallback_Resolver
{
    public class FallbackResolver : MonoBehaviour
    {
        private IFallbackResolverHandle _fallbackHandle;
        private IInjectionMapHandle _scoreMapHandle;
        private IInjectionMapHandle _audioMapHandle;
        private IInjectedObjectHandle _hudHandle;
        private IInjectedObjectHandle _loggerHandle;

        private void Start()
        {
            var root = InjectionLayerManager.GetRootLayer();

            // The old system still provides the audio player
            var oldLocator = new OldServiceLocator();
            oldLocator.Register<IAudioPlayer>(new LegacyAudioPlayer());
            _fallbackHandle = Injector.RegisterFallbackResolver(new LegacyBridge(oldLocator));

            // ScoreService comes from the map, IAudioPlayer isn't bound so it comes from the old locator (logs a warning the first time)
            _scoreMapHandle = Injector.RegisterMap<ScoreMap>(root);
            var hud = new ScoreHud();
            _hudHandle = Injector.Inject(hud, root);
            hud.AddPoints(10);

            // ScoreLogger still uses the old [OldInject] attribute, LegacyBridge lists it, so its field is injected all the same (logs a warning)
            var logger = new ScoreLogger();
            _loggerHandle = Injector.Inject(logger, root);
            logger.LogScore();

            // Binding the replacement doesn't switch over yet: IAudioPlayer was resolved through the old locator before,
            // so it keeps coming from there and every instance in use stays the same (logs a warning)
            _audioMapHandle = Injector.RegisterMap<AudioMap>(root);
            using (var audio = Injector.ResolveHandle<IAudioPlayer>(root))
            {
                audio.GetInstance().Play("Resolved after binding the new player");
            }

            // The old system drops its audio player: the injector clears the field, like releasing a map would
            oldLocator.Remove<IAudioPlayer>();
            Debug.Log($"HUD still has audio: {hud.HasAudio}"); // False

            // The old locator no longer has it, so the binding takes over
            using (var audio = Injector.ResolveHandle<IAudioPlayer>(root))
            {
                audio.GetInstance().Play("Resolved after the old player was removed");
            }
        }

        private void OnDestroy()
        {
            _loggerHandle.Dispose();
            _hudHandle.Dispose();
            _audioMapHandle.Dispose();
            _scoreMapHandle.Dispose();
            _fallbackHandle.Dispose();
        }
    }
}
