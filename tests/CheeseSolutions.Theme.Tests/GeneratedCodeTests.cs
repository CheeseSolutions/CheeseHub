namespace CheeseSolutions.Theme.Tests;

public sealed class GeneratedCodeTests
{
    /// <summary>Tokens.g.cs is tokens.json: CI fails when one changed without the other.</summary>
    [Fact]
    public void Generated_code_matches_tokens_json()
    {
        var expected = TokenCodeGen.Generate(File.ReadAllText(TokenCodeGen.TokensPath));
        if (Environment.GetEnvironmentVariable("CHEESE_REGENERATE_TOKENS") == "1")
        {
            File.WriteAllText(TokenCodeGen.GeneratedPath, expected);
        }
        var actual = File.Exists(TokenCodeGen.GeneratedPath) ? File.ReadAllText(TokenCodeGen.GeneratedPath).ReplaceLineEndings("\n") : "";
        Assert.True(expected == actual,
            "src/CheeseSolutions.Theme/Tokens.g.cs is out of date: CHEESE_REGENERATE_TOKENS=1 dotnet test --project tests/CheeseSolutions.Theme.Tests");
    }
}
