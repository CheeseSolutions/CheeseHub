namespace CheeseSolutions.Avalonia.Tests;

public sealed class AppIconTests
{
    [Fact]
    public void Uri_names_the_assets_path_the_sdk_embeds()
    {
        Assert.Equal(new Uri("avares://CheeseGit/Assets/icon.png"), AppIcon.Uri("CheeseGit"));
    }

    [Fact]
    public void An_assembly_names_its_own_icon()
    {
        Assert.Equal(new Uri("avares://CheeseSolutions.Avalonia.Tests/Assets/icon.png"), AppIcon.Uri(typeof(AppIconTests).Assembly));
    }
}
