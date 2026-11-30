namespace BetterInjectionSystem.Samples.Unity._09_Scene_Layer
{
    public class ScoreService
    {
        public int Score { get; private set; }

        public void Add(int points) => Score += points;
    }
}
