using BetterInjectionSystem.Attributes;
using BetterInjectionSystem.Interfaces;
using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._17_Fallback_Resolver
{
    public interface IAudioPlayer
    {
        void Play(string clip);
    }

    // Still registered in the old locator
    public class LegacyAudioPlayer : IAudioPlayer
    {
        public void Play(string clip) => Debug.Log($"[Legacy audio] {clip}");
    }

    // Its replacement, bound in a map
    public class NewAudioPlayer : IAudioPlayer
    {
        public void Play(string clip) => Debug.Log($"[New audio] {clip}");
    }

    // Already migrated to the injector
    public class ScoreService
    {
        public int Score { get; private set; }

        public void Add(int points) => Score += points;
    }

    // Gets ScoreService from a map and IAudioPlayer from the old locator, without knowing where either comes from
    public class ScoreHud
    {
        [Inject] private readonly ScoreService _score;
        [Inject] private readonly IAudioPlayer _audio;

        public bool HasAudio => _audio != null;

        public void AddPoints(int points)
        {
            _score.Add(points);
            _audio.Play($"Score is now {_score.Score}");
        }
    }

    // Not migrated yet: still marks its field with the old system's attribute. The injector fills it while LegacyBridge is registered
    // (logs a warning the first time), migrating it means replacing [OldInject] with [Inject].
    // The sample's .globalconfig lists [OldInject] for the analyzer as well, so the field gets no "never assigned" warning
    public class ScoreLogger
    {
        [OldInject] private readonly ScoreService _score;

        public void LogScore() => Debug.Log($"Logged score: {_score.Score}");
    }

    public class ScoreMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<ScoreService>().AsSingleton();
        }

        public void Deconstruct() { }
    }

    public class AudioMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<NewAudioPlayer>().As<IAudioPlayer>().AsSingleton();
        }

        public void Deconstruct() { }
    }
}
