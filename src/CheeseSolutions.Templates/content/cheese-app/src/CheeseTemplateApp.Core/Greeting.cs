namespace CheeseTemplateApp.Core;

/// <summary>A placeholder for the domain: replace it with CheeseTemplateApp's first real type.</summary>
public static class Greeting
{
    public static string For(string name) =>
        string.IsNullOrWhiteSpace(name) ? "Hello from CheeseTemplateApp." : $"Hello, {name.Trim()}, from CheeseTemplateApp.";
}
