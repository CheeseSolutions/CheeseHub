using System.Net;

namespace CheeseSolutions.Updater.Tests;

public sealed class ReleaseNoticeServiceTests
{
    private sealed class FakeGitHub(string json) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }

    private static string Release(string tag, bool prerelease = false) =>
        $$"""{"tag_name":"{{tag}}","body":"- Notes","html_url":"https://example.org/{{tag}}","draft":false,"prerelease":{{(prerelease ? "true" : "false")}}}""";

    // The GitHub path: no channel, whatever the machine running the tests is.
    private static readonly UpdaterOptions Options = new("CheeseGit", "CheeseSolutions/CheeseGit", "1.0.0") { HowToUpdate = "Use apt.", ChannelStateUrl = null };

    private const string StateUrl = "https://example.test/flatpak/state.json";

    private static readonly UpdaterOptions ChannelOptions = Options with { ChannelStateUrl = StateUrl };

    /// <summary>URL → (status, body); every other URL answers 404. Records what was asked.</summary>
    private sealed class FakeWeb(Dictionary<string, (HttpStatusCode Status, string Body)> answers) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            Asked.Add(url);
            var (status, body) = answers.TryGetValue(url, out var answer) ? answer : (HttpStatusCode.NotFound, "");
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static string State(string app, string tag) => $$"""{ "apps": { "{{app}}": "{{tag}}", "Other": "v9.0.0" } }""";

    private const string Latest = "https://api.github.com/repos/CheeseSolutions/CheeseGit/releases/latest";

    private static string ByTag(string tag) => $"https://api.github.com/repos/CheeseSolutions/CheeseGit/releases/tags/{tag}";

    [Fact]
    public async Task A_newer_release_is_offered()
    {
        using var github = new FakeGitHub(Release("v1.1.0"));
        var service = new ReleaseNoticeService(Options, github);

        var update = await service.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new AvailableUpdate("1.1.0", "- Notes", "https://example.org/v1.1.0"), update);
        Assert.Equal(UpdateMode.NoticeOnly, service.Mode);
        Assert.Equal("Use apt.", ((IUpdateService)service).HowToUpdate);
        Assert.Equal("CheeseGit/1", github.Request!.Headers.UserAgent.ToString());
    }

    [Theory]
    [InlineData("v1.0.0", false)]
    [InlineData("v0.9.0", false)]
    [InlineData("v2.0.0-nightly.20261209", true)]
    public async Task Older_same_and_prereleases_are_not(string tag, bool prerelease)
    {
        using var github = new FakeGitHub(Release(tag, prerelease));
        Assert.Null(await new ReleaseNoticeService(Options, github).CheckAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_channel_tag_is_offered_with_its_notes()
    {
        using var web = new FakeWeb(new()
        {
            [StateUrl] = (HttpStatusCode.OK, State("CheeseGit", "v1.1.0")),
            [ByTag("v1.1.0")] = (HttpStatusCode.OK, Release("v1.1.0")),
            [Latest] = (HttpStatusCode.OK, Release("v1.2.0")),
        });

        var update = await new ReleaseNoticeService(ChannelOptions, web).CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new AvailableUpdate("1.1.0", "- Notes", "https://example.org/v1.1.0"), update);
        Assert.DoesNotContain(Latest, web.Asked);
    }

    [Fact]
    public async Task A_newer_GitHub_release_the_channel_does_not_serve_yet_is_not_offered()
    {
        using var web = new FakeWeb(new()
        {
            [StateUrl] = (HttpStatusCode.OK, State("CheeseGit", "v1.0.0")),
            [Latest] = (HttpStatusCode.OK, Release("v1.1.0")),
        });

        Assert.Null(await new ReleaseNoticeService(ChannelOptions, web).CheckAsync(TestContext.Current.CancellationToken));
        Assert.Equal([StateUrl], web.Asked);
    }

    [Fact]
    public async Task Without_notes_the_notice_links_the_release_page()
    {
        using var web = new FakeWeb(new() { [StateUrl] = (HttpStatusCode.OK, State("CheeseGit", "v1.1.0")) });

        var update = await new ReleaseNoticeService(ChannelOptions, web).CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new AvailableUpdate("1.1.0", null, "https://github.com/CheeseSolutions/CheeseGit/releases/tag/v1.1.0"), update);
    }

    [Fact]
    public async Task An_app_the_channel_does_not_list_falls_back_to_GitHub()
    {
        using var web = new FakeWeb(new()
        {
            [StateUrl] = (HttpStatusCode.OK, State("CheeseFM", "v2.0.0")),
            [Latest] = (HttpStatusCode.OK, Release("v1.1.0")),
        });

        var update = await new ReleaseNoticeService(ChannelOptions, web).CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal("1.1.0", update?.Version);
    }

    [Fact]
    public async Task A_channel_that_cannot_be_read_throws_and_never_asks_GitHub()
    {
        using var web = new FakeWeb(new() { [Latest] = (HttpStatusCode.OK, Release("v1.1.0")) });

        await Assert.ThrowsAsync<HttpRequestException>(() => new ReleaseNoticeService(ChannelOptions, web).CheckAsync(TestContext.Current.CancellationToken));
        Assert.Equal([StateUrl], web.Asked);
    }

    [Theory]
    [InlineData(true, "io.github.CheeseSolutions.CheeseGit", UpdaterOptions.FlatpakStateUrl)]
    [InlineData(true, null, UpdaterOptions.PackagesStateUrl)]
    [InlineData(true, "", UpdaterOptions.PackagesStateUrl)]
    [InlineData(false, null, null)]
    [InlineData(false, "io.github.CheeseSolutions.CheeseGit", null)]
    public void The_channel_follows_the_install(bool linux, string? flatpakId, string? expected) =>
        Assert.Equal(expected, UpdaterOptions.ChannelStateUrlFor(linux, flatpakId));
}
