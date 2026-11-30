using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._05_Lifetimes
{
    public class LifetimeMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<SingletonObject>().AsSingleton(); // One instance, everywhere
            container.Bind<TransientObject>().AsTransient(); // A new instance on every resolve
            container.Bind<CachedObject>().AsCached();       // One instance per layer it is resolved from
        }

        public void Deconstruct() { }
    }
}
