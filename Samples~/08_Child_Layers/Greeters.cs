namespace BetterInjectionSystem.Samples.Unity._08_Child_Layers
{
    public interface IGreeter
    {
        string Greet(string name);
    }

    public class FormalGreeter : IGreeter
    {
        public string Greet(string name) => $"Good day, {name}.";
    }

    public class CasualGreeter : IGreeter
    {
        public string Greet(string name) => $"Hey {name}!";
    }

    public class GreetingCounter
    {
        public int Count { get; set; }
    }
}
