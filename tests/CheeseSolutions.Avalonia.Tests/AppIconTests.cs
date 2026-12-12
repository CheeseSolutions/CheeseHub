namespace CheeseSolutions.Avalonia.Tests;

public sealed class AppIconTests
{
    [Fact]
    public void Uri_names_the_assets_path_the_sdk_embeds()
    {
        Assert.Equal(new Uri("avares://CheeseGit/Assets/icon.png"), AppIcon.Uri("CheeseGit"));
    }
}
