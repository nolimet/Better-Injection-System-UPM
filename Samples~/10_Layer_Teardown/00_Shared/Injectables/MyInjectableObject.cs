namespace BetterInjectionSystem.Samples.Unity._00_Shared.Injectables
{
    public class MyInjectableObject
    {
        public string MyValue;
        public string MySecondValue;

        public MyInjectableObject()
        {
            MyValue = "Default";
            MySecondValue = "Other Default";
        }

        public MyInjectableObject(string myValue, string mySecondValue)
        {
            MyValue = myValue;
            MySecondValue = mySecondValue;
        }
    }
}
