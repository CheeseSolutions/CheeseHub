namespace CheeseSolutions.Platform.Tests;

public sealed class AppPathsTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "cheese-root");
    private static readonly string Home = Path.Combine(Root, "home");

    private static HostEnvironment Host(HostOs os, params (string Name, string Value)[] env) => new(
        os,
        name => env.FirstOrDefault(e => e.Name == name).Value,
        Home,
        Path.Combine(Root, "Roaming"),
        Path.Combine(Root, "Local"));

    [Fact]
    public void Windows_uses_roaming_config_and_local_data()
    {
        var paths = AppPaths.For("CheeseGit", Host(HostOs.Windows));
        Assert.Equal(Path.Combine(Root, "Roaming", "CheeseHub", "CheeseGit"), paths.Config);
        Assert.Equal(Path.Combine(Root, "Local", "CheeseHub", "CheeseGit"), paths.Data);
        Assert.Equal(Path.Combine(Root, "Local", "CheeseHub", "CheeseGit", "Cache"), paths.Cache);
        Assert.Equal(Path.Combine(Root, "Local", "CheeseHub", "CheeseGit", "logs"), paths.Logs);
    }

    [Fact]
    public void MacOS_uses_the_Library_folders()
    {
        var paths = AppPaths.For("CheeseFM", Host(HostOs.MacOS));
        var support = Path.Combine(Home, "Library", "Application Support", "CheeseHub", "CheeseFM");
        Assert.Equal(support, paths.Config);
        Assert.Equal(Path.Combine(support, "Data"), paths.Data);
        Assert.Equal(Path.Combine(Home, "Library", "Caches", "CheeseHub", "CheeseFM"), paths.Cache);
        Assert.Equal(Path.Combine(Home, "Library", "Logs", "CheeseHub", "CheeseFM"), paths.Logs);
    }

    [Fact]
    public void Linux_follows_XDG_with_the_spec_defaults()
    {
        var paths = AppPaths.For("CheeseCAD", Host(HostOs.Linux));
        Assert.Equal(Path.Combine(Home, ".config", "CheeseHub", "CheeseCAD"), paths.Config);
        Assert.Equal(Path.Combine(Home, ".local", "share", "CheeseHub", "CheeseCAD"), paths.Data);
        Assert.Equal(Path.Combine(Home, ".cache", "CheeseHub", "CheeseCAD"), paths.Cache);
        Assert.Equal(Path.Combine(Home, ".local", "share", "CheeseHub", "CheeseCAD", "logs"), paths.Logs);
    }

    [Fact]
    public void Linux_reads_XDG_variables_and_ignores_relative_ones()
    {
        var config = Path.Combine(Root, "xdg-config");
        var paths = AppPaths.For("CheeseCAD", Host(HostOs.Linux, ("XDG_CONFIG_HOME", config), ("XDG_DATA_HOME", "relative/data")));
        Assert.Equal(Path.Combine(config, "CheeseHub", "CheeseCAD"), paths.Config);
        Assert.Equal(Path.Combine(Home, ".local", "share", "CheeseHub", "CheeseCAD"), paths.Data);
    }

    [Fact]
    public void The_app_home_variable_moves_one_app()
    {
        var home = Path.Combine(Root, "portable");
        var paths = AppPaths.For("CheeseGit", Host(HostOs.Windows, ("CHEESEGIT_HOME", home), ("CHEESEHUB_HOME", Path.Combine(Root, "suite"))));
        Assert.Equal(new AppPaths(Path.Combine(home, "config"), Path.Combine(home, "data"), Path.Combine(home, "cache"), Path.Combine(home, "data", "logs")), paths);
    }

    [Fact]
    public void The_suite_home_variable_moves_every_app()
    {
        var suite = Path.Combine(Root, "suite");
        var paths = AppPaths.For("CheeseFM", Host(HostOs.MacOS, ("CHEESEHUB_HOME", suite)));
        Assert.Equal(Path.Combine(suite, "config", "CheeseFM"), paths.Config);
        Assert.Equal(Path.Combine(suite, "data", "CheeseFM"), paths.Data);
        Assert.Equal(Path.Combine(suite, "cache", "CheeseFM"), paths.Cache);
    }

    [Fact]
    public void Either_home_variable_redirects_the_folders_and_a_relative_one_does_not()
    {
        Assert.False(AppPaths.IsRedirected("CheeseGit", Host(HostOs.Linux)));
        Assert.True(AppPaths.IsRedirected("CheeseGit", Host(HostOs.Linux, ("CHEESEGIT_HOME", Path.Combine(Root, "git")))));
        Assert.True(AppPaths.IsRedirected("CheeseGit", Host(HostOs.Windows, ("CHEESEHUB_HOME", Path.Combine(Root, "suite")))));
        Assert.False(AppPaths.IsRedirected("CheeseGit", Host(HostOs.Linux, ("CHEESEGIT_HOME", "relative"), ("CHEESEFM_HOME", Path.Combine(Root, "fm")))));
    }

    [Fact]
    public void The_home_variable_is_the_upper_case_name() => Assert.Equal("CHEESEFM_HOME", AppPaths.HomeVariable("CheeseFM"));
}
