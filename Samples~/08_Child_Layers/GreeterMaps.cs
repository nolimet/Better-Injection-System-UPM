using BetterInjectionSystem.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._08_Child_Layers
{
    public class ParentGreeterMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            container.Bind<FormalGreeter>().As<IGreeter>().AsSingleton();
            container.Bind<GreetingCounter>().AsSingleton();
        }

        public void Deconstruct() { }
    }

    public class ChildGreeterMap : IInjectionMap
    {
        public void Construct(DiContainer container)
        {
            // Overrides the IGreeter of the parent layer, but only for the child layer and its own children
            container.Bind<CasualGreeter>().As<IGreeter>().AsSingleton();
        }

        public void Deconstruct() { }
    }
}
