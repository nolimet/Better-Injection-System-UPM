using BetterInjectionSystem.Attributes;

namespace BetterInjectionSystem.Samples.Unity._08_Child_Layers
{
    // Injection is not limited to MonoBehaviours, any class with [Inject] fields can be injected
    public class Greeting
    {
        [Inject] private readonly IGreeter _greeter;
        [Inject] private readonly GreetingCounter _counter;

        public string Say(string name)
        {
            _counter.Count++;
            return $"{_greeter.Greet(name)} (greeting {_counter.Count})";
        }
    }
}
