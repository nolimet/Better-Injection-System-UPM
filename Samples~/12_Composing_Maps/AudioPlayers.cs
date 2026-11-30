using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._12_Composing_Maps
{
    public interface IAudioPlayer
    {
        void Play(string clip);
    }

    public interface IVolumeControl
    {
        float Volume { get; set; }
    }

    public class AudioPlayer : IAudioPlayer, IVolumeControl
    {
        public float Volume { get; set; } = 1f;

        public void Play(string clip) => Debug.Log($"Playing {clip} at volume {Volume}");
    }

    public class MutedAudioPlayer : IAudioPlayer
    {
        public void Play(string clip) => Debug.Log($"Muted, skipped {clip}");
    }

    public class InputReader
    {
        public string Device => "Keyboard";
    }
}
