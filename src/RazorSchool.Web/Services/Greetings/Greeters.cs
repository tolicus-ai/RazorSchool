namespace RazorSchool.Web.Services.Greetings;

// Keyed services (.NET 8+): several implementations of one interface, picked by a key.
//   services.AddKeyedSingleton<IGreeter, FormalGreeter>(GreeterKeys.Formal);
//   public MyPage([FromKeyedServices(GreeterKeys.Formal)] IGreeter greeter) { ... }

public interface IGreeter
{
    string Greet(string name);
}

public static class GreeterKeys
{
    public const string Formal = "formal";
    public const string Casual = "casual";
}

public sealed class FormalGreeter : IGreeter
{
    public string Greet(string name) => $"Good day, {name}. Welcome to RazorSchool.";
}

public sealed class CasualGreeter : IGreeter
{
    public string Greet(string name) => $"Hey {name}! Great to see you.";
}
