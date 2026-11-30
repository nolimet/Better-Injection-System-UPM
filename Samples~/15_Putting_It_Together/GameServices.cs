using UnityEngine;

namespace BetterInjectionSystem.Samples.Unity._15_Putting_It_Together
{
    // Lives as long as the application
    public class SoundEffects
    {
        public SoundEffects() => Debug.Log("Sound effects loaded");

        public void Play(string effect) => Debug.Log($"*{effect}*");
    }

    // Lives as long as the level
    public class LevelScore
    {
        public int Score { get; private set; }

        public void Add(int points) => Score += points;
    }

    // Rented from a pool, a factory hands it the services it needs
    public class Enemy
    {
        private static int _created;

        private readonly SoundEffects _sounds;
        private readonly LevelScore _score;

        public int Number { get; }

        public Enemy(SoundEffects sounds, LevelScore score)
        {
            _sounds = sounds;
            _score = score;
            Number = ++_created;
        }

        public void Kill()
        {
            _sounds.Play("explosion");
            _score.Add(100);
            Debug.Log($"Enemy #{Number} defeated, score: {_score.Score}");
        }
    }
}
