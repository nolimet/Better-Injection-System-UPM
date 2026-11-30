using BetterInjectionSystem.Samples.Unity._00_Shared.Interfaces;

namespace BetterInjectionSystem.Samples.Unity._00_Shared.Injectables
{
    public class AliasInjectableObject : MyInjectableObject, IInjectableInterface
    {
        public string InterfaceValue { get; set; }

        public AliasInjectableObject()
        {
            InterfaceValue = "Default Interface Value";
        }

        public AliasInjectableObject(string interfaceValue, string myValue, string mySecondValue) : base(myValue, mySecondValue)
        {
            InterfaceValue = interfaceValue;
        }
    }
}
