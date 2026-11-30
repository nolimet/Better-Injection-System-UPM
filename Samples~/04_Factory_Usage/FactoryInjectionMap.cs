using BetterInjectionSystem.Interfaces;
using BetterInjectionSystem.Samples.Unity._00_Shared.Injectables;

namespace BetterInjectionSystem.Samples.Unity._04_Factory_Usage
{
    public class FactoryInjectionMap : IInjectionMap
    {
        private int _counter;

        public void Construct(DiContainer container)
        {
            container.Bind(FactoryMethod).AsTransient();
        }

        public void Deconstruct() { }

        private MyInjectableObject FactoryMethod()
        {
            _counter++;
            return new MyInjectableObject(_counter.ToString(), "Value2");
        }
    }
}
