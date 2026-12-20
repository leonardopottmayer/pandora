using System.Collections.Concurrent;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>
/// A Radar plugin that never leaves the process: a test puts the items a feed has in <see cref="Feeds"/>, keyed by
/// a <c>test:name</c> address, and the fetch returns them. A feed set to null fails, like an unreachable site.
/// </summary>
public sealed class FakeRadarPlugin : IRadarPlugin
{
    public const string PluginKey = "test-feed";

    public static ConcurrentDictionary<string, IReadOnlyList<FetchedItem>?> Feeds { get; } = new();

    public string Key => PluginKey;

    public bool CanFollow => true;

    /// <summary>A search for a query reads <see cref="Feeds"/> at <c>search:query</c>.</summary>
    public bool CanSearch => true;

    public IReadOnlyList<PluginField> Fields { get; } = [new("url", "radar.fields.feedUrl", "text", true)];

    public bool Recognizes(string input) => input.StartsWith("test:", StringComparison.Ordinal);

    public Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default) =>
        Task.FromResult(values.TryGetValue("url", out var url) && Feeds.ContainsKey(url)
            ? Result<ResolvedSource>.Success(new ResolvedSource(new Dictionary<string, string> { ["url"] = url }, $"Feed {url[5..]}", null))
            : Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]));

    public Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default) =>
        Feeds.TryGetValue(config["url"], out var items) && items is not null
            ? Task.FromResult(new FetchResult(items, null))
            : throw new HttpRequestException("503 Service Unavailable");

    public Task<FetchResult> SearchAsync(string query, string? language, string? state, CancellationToken ct = default) =>
        Feeds.TryGetValue("search:" + query, out var items) && items is not null
            ? Task.FromResult(new FetchResult(items, null))
            : throw new HttpRequestException("503 Service Unavailable");

    public static FetchedItem Item(string id, string title, DateTimeOffset? publishedAt, ItemExtra? extra = null, string? url = null) =>
        new(id, url ?? $"https://example.com/{id}?utm_source=rss", title, "Author", publishedAt, $"About {title}", null, null, extra ?? ItemExtra.None);
}
