namespace BetterInjectionSystem.Samples.Unity._05_Lifetimes
{
    public interface ICountedObject
    {
        int Number { get; }
    }

    // Every type counts its own instances, so the number shows whether a resolve created a new one

    public class SingletonObject : ICountedObject
    {
        private static int _created;
        public int Number { get; } = ++_created;
    }

    public class TransientObject : ICountedObject
    {
        private static int _created;
        public int Number { get; } = ++_created;
    }

    public class CachedObject : ICountedObject
    {
        private static int _created;
        public int Number { get; } = ++_created;
    }
}
