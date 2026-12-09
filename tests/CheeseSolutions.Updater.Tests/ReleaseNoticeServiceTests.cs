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

    private static readonly UpdaterOptions Options = new("CheeseGit", "CheeseSolutions/CheeseGit", "1.0.0") { HowToUpdate = "Use apt." };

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
}
