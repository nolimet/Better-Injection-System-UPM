using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._07_Transient_Disposal
{
    public class ConnectionMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<DatabaseConnection>().AsTransient();
        }

        public void Deconstruct() { }
    }
}
