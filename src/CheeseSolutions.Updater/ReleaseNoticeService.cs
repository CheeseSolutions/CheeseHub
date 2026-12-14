using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CheeseSolutions.Updater;

/// <summary>
/// For builds the system updates: compares the running version with what the install's channel serves (ADR 0026), or
/// GitHub's latest stable release; never downloads.
/// </summary>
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

    /// <summary>
    /// With <see cref="UpdaterOptions.ChannelStateUrl"/> (ADR 0026): the tag that channel serves for this app, so the
    /// notice never offers what the package manager cannot install yet; GitHub's latest release when the channel does
    /// not list the app. A channel that cannot be read throws, and the caller shows no notice.
    /// </summary>
    public async Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default)
    {
        if (_options.ChannelStateUrl is { } stateUrl && await ChannelTagAsync(stateUrl, ct).ConfigureAwait(false) is { } tag)
        {
            if (Versions.Compare(tag, _options.CurrentVersion) <= 0) return null;
            var notes = await ReleaseAsync(_options.ReleaseByTagApi(tag), ct).ConfigureAwait(false);
            var version = tag.TrimStart('v', 'V');
            return new AvailableUpdate(version, notes?.Body, notes?.HtmlUrl ?? _options.ReleasePage(version));
        }
        var release = await GetAsync(_options.LatestReleaseApi, ReleaseJsonContext.Default.GithubRelease, ct).ConfigureAwait(false);
        if (release?.TagName is not { Length: > 0 } latest || release.Draft || release.Prerelease) return null;
        if (Versions.Compare(latest, _options.CurrentVersion) <= 0) return null;
        return new AvailableUpdate(latest.TrimStart('v', 'V'), release.Body, release.HtmlUrl);
    }

    /// <summary>The app's tag in a channel's state.json (<c>{"apps":{"CheeseGit":"v1.2.3"}}</c>); null when not listed.</summary>
    private async Task<string?> ChannelTagAsync(string stateUrl, CancellationToken ct)
    {
        var state = await GetAsync(stateUrl, ReleaseJsonContext.Default.ChannelState, ct).ConfigureAwait(false);
        return state?.Apps is { } apps && apps.TryGetValue(_options.AppName, out var tag) && tag is { Length: > 0 } ? tag : null;
    }

    /// <summary>The release's notes for the notice; null when GitHub does not answer (the notice still shows).</summary>
    private async Task<GithubRelease?> ReleaseAsync(string url, CancellationToken ct)
    {
        try
        {
            return await GetAsync(url, ReleaseJsonContext.Default.GithubRelease, ct).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || (e is TaskCanceledException && !ct.IsCancellationRequested))
        {
            return null;
        }
    }

    private async Task<T?> GetAsync<T>(string url, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken ct)
    {
        using var stream = await _http.GetStreamAsync(new Uri(url), ct).ConfigureAwait(false);
        return await JsonSerializer.DeserializeAsync(stream, type, ct).ConfigureAwait(false);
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

internal sealed record ChannelState([property: JsonPropertyName("apps")] Dictionary<string, string>? Apps);

[JsonSerializable(typeof(GithubRelease))]
[JsonSerializable(typeof(ChannelState))]
internal sealed partial class ReleaseJsonContext : JsonSerializerContext;
