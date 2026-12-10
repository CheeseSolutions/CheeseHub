using CheeseTemplateApp.Core;

namespace CheeseTemplateApp.Core.Tests;

public sealed class GreetingTests
{
    [Theory]
    [InlineData("", "Hello from CheeseTemplateApp.")]
    [InlineData("  Ada ", "Hello, Ada, from CheeseTemplateApp.")]
    public void Greets(string name, string expected) => Assert.Equal(expected, Greeting.For(name));
}
