namespace CheeseSolutions.Build.Tests;

/// <summary>The command line itself: doctor's options and the exit codes every command shares.</summary>
public sealed class CliTests : IDisposable
{
    private readonly AppRepo _repo = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _repo.Dispose();
    }

    private int Cheese(params string[] args) => Cli.Run(args, new(_repo.Root, _output, _error, new FakeRunner(_repo.Root), TimeProvider.System));

    [Fact]
    public void Doctor_warns_with_exit_0_and_strict_fails_on_a_warning()
    {
        Assert.Equal(0, Cheese("doctor", "--strict"));

        _repo.Delete("README.md");
        Assert.Equal(0, Cheese("doctor"));
        Assert.Equal(1, Cheese("doctor", ".", "--strict"));
        Assert.Contains("readme", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Doctor_writes_markdown_on_request()
    {
        Assert.Equal(0, Cheese("doctor", "--format", "md"));
        Assert.StartsWith("#", _output.ToString(), StringComparison.Ordinal);
        Assert.Equal(2, Cheese("doctor", "--format", "html"));
    }

    [Fact]
    public void Doctor_needs_a_repo_root()
    {
        Assert.Equal(2, Cheese("doctor", "src"));
        Assert.Contains("is not a repo root", _error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("bogus")]
    [InlineData("publish")]
    [InlineData("changes", "release", "--nope")]
    [InlineData("version", "extra")]
    public void Usage_errors_exit_2_and_point_to_help(params string[] args)
    {
        Assert.Equal(2, Cheese(args));
        Assert.Contains("--help", _error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Help_lists_every_command()
    {
        Assert.Equal(0, Cheese("--help"));
        foreach (var command in new[] { "doctor", "changes", "version", "publish", "package", "manifests" })
        {
            Assert.Contains(command, _output.ToString(), StringComparison.Ordinal);
        }
    }
}
