using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;

namespace BetterInjectionSystem.Samples.Unity._02_Alias_Injection
{
    public class AliasInjectionMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<AliasInjectableObject>().AsAll().AsSingleton();
        }

        public void Deconstruct() { }
    }
}
