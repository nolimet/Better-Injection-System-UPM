using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;

namespace BetterInjectionSystem.Samples.Unity._03_Resolver
{
    public class ResolverMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            // Resolvable as AliasInjectableObject and as each of its base types, IInjectableInterface included
            container.Bind<AliasInjectableObject>().AsAll().AsSingleton();
        }

        public void Deconstruct() { }
    }
}
