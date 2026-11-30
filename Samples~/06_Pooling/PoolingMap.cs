using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._06_Pooling
{
    public class PoolingMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            // Keeps up to 10 bullets in the pool, NonLazy creates 5 of them right away instead of on the first resolve
            container.Bind<Bullet>().AsPooled(maxPoolSize: 10, poolWarmup: 5).NonLazy();
        }

        public void Deconstruct() { }
    }
}
