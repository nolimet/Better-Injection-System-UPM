namespace BetterInjectionSystem.Samples.Unity._06_Pooling
{
    public class Bullet
    {
        public static int Created { get; private set; }

        public int Number { get; }
        public int TimesFired { get; set; }

        public Bullet()
        {
            Number = ++Created;
        }
    }
}
