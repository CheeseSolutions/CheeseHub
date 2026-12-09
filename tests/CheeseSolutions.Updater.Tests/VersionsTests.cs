namespace CheeseSolutions.Updater.Tests;

public sealed class VersionsTests
{
    [Theory]
    [InlineData("1.2.3", "1.2.3", 0)]
    [InlineData("v1.2.3", "1.2.3", 0)]
    [InlineData("1.2.4", "1.2.3", 1)]
    [InlineData("1.10.0", "1.9.0", 1)]
    [InlineData("1.2.3", "1.2.3-nightly.20261209", 1)]
    [InlineData("1.2.3-nightly.20261210", "1.2.3-nightly.20261209", 1)]
    [InlineData("1.2.3-nightly.20261209.2", "1.2.3-nightly.20261209", 1)]
    [InlineData("1.2.3-nightly.20261209.10", "1.2.3-nightly.20261209.9", 1)]
    [InlineData("1.2.3+abc", "1.2.3", 0)]
    [InlineData("garbage", "0.0.1", -1)]
    [InlineData("garbage", "junk", 0)]
    public void Compare_orders_release_versions(string a, string b, int expected)
    {
        Assert.Equal(expected, Math.Sign(Versions.Compare(a, b)));
        Assert.Equal(-expected, Math.Sign(Versions.Compare(b, a)));
    }

    [Theory]
    [InlineData("linux-x64-nightly", true)]
    [InlineData("linux-x64", false)]
    [InlineData(null, false)]
    public void Nightly_channels_end_in_nightly(string? channel, bool nightly) => Assert.Equal(nightly, Versions.IsNightlyChannel(channel));

    [Theory]
    [InlineData("win-arm64-nightly", "win-arm64")]
    [InlineData("win-arm64", "win-arm64")]
    public void The_stable_channel_drops_the_suffix(string channel, string stable) => Assert.Equal(stable, Versions.StableChannel(channel));

    [Fact]
    public void The_test_assembly_is_a_system_managed_build() =>
        Assert.True(UpdaterOptions.IsSystemManagedBuild(typeof(VersionsTests).Assembly));

    [Fact]
    public void The_library_itself_is_not() =>
        Assert.False(UpdaterOptions.IsSystemManagedBuild(typeof(Versions).Assembly));

    [Fact]
    public void Options_build_the_GitHub_addresses()
    {
        var options = new UpdaterOptions("CheeseGit", "CheeseSolutions/CheeseGit", "1.0.0");
        Assert.Equal("https://github.com/CheeseSolutions/CheeseGit/releases/tag/v1.2.0", options.ReleasePage("1.2.0"));
        Assert.Equal("https://api.github.com/repos/CheeseSolutions/CheeseGit/releases/latest", options.LatestReleaseApi);
    }
}
