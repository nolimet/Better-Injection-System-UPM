using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;

namespace BetterInjectionSystem.Samples.Unity._01_Hello_Injection
{
    public class MyFirstMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<MyInjectableObject>().AsSingleton();
        }

        public void Deconstruct() { }
    }
}
