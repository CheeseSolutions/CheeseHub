using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CheeseSolutions.Updater;

/// <summary>For builds the system updates: asks GitHub for the latest stable release and compares versions; never downloads.</summary>
public sealed class ReleaseNoticeService : IUpdateService
{
    private readonly UpdaterOptions _options;
    private readonly HttpClient _http;

    public ReleaseNoticeService(UpdaterOptions options, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.Timeout = TimeSpan.FromSeconds(20);
        // GitHub's API rejects requests without a User-Agent.
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(options.AppName, "1"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }

    public UpdateMode Mode => UpdateMode.NoticeOnly;

    public string? HowToUpdate => _options.HowToUpdate;

    public async Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default)
    {
        using var stream = await _http.GetStreamAsync(new Uri(_options.LatestReleaseApi), ct).ConfigureAwait(false);
        var release = await JsonSerializer.DeserializeAsync(stream, ReleaseJsonContext.Default.GithubRelease, ct).ConfigureAwait(false);
        if (release?.TagName is not { Length: > 0 } tag || release.Draft || release.Prerelease) return null;
        if (Versions.Compare(tag, _options.CurrentVersion) <= 0) return null;
        return new AvailableUpdate(tag.TrimStart('v', 'V'), release.Body, release.HtmlUrl);
    }

    public Task DownloadAsync(AvailableUpdate update, Action<int> progress, CancellationToken ct = default) => throw new NotSupportedException();

    public void ApplyAndRestart(AvailableUpdate update) => throw new NotSupportedException();

    public void ApplyOnExit(AvailableUpdate update) => throw new NotSupportedException();
}

internal sealed record GithubRelease(
    [property: JsonPropertyName("tag_name")] string? TagName,
    [property: JsonPropertyName("body")] string? Body,
    [property: JsonPropertyName("html_url")] string? HtmlUrl,
    [property: JsonPropertyName("draft")] bool Draft,
    [property: JsonPropertyName("prerelease")] bool Prerelease);

[JsonSerializable(typeof(GithubRelease))]
internal sealed partial class ReleaseJsonContext : JsonSerializerContext;
