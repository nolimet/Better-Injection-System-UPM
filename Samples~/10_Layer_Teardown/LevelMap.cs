using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;

namespace BetterInjectionSystem.Samples.Unity._10_Layer_Teardown
{
    public class LevelMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<MyInjectableObject>().AsSingleton();
        }

        public void Deconstruct() { }
    }
}
