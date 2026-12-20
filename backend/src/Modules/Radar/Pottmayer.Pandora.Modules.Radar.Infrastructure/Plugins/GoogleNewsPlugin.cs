using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// Google News search (R4): its public RSS (<c>news.google.com/rss/search</c>) for a topic, in a language and country.
/// Search only. Links point to Google's redirect, so the same article from another plugin is grouped by stories, not by URL.
/// </summary>
internal sealed class GoogleNewsPlugin(HttpClient http) : IRadarPlugin
{
    public string Key => "google-news";

    public bool CanFollow => false;

    public bool CanSearch => true;

    public IReadOnlyList<PluginField> Fields { get; } = [];

    public bool Recognizes(string input) => false;

    public Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default) =>
        Task.FromResult(Result<ResolvedSource>.Failure([RadarErrors.PluginNotFound]));

    public Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default) =>
        throw new NotSupportedException("google-news only searches.");

    public async Task<FetchResult> SearchAsync(string query, string? language, string? state, CancellationToken ct = default)
    {
        var (body, newState) = await FeedHttp.GetAsync(http, SearchUrl(query, language), state, ct);
        return body is null ? new FetchResult([], newState) : new FetchResult(FeedParser.Parse(FeedHttp.ParseXml(body)).Items, newState);
    }

    /// <summary>Portuguese reads Brazil's edition; anything else falls back to the US edition in English.</summary>
    internal static string SearchUrl(string query, string? language)
    {
        var (hl, gl, ceid) = (language ?? "en").Split('-')[0].ToLowerInvariant() switch
        {
            "pt" => ("pt-BR", "BR", "BR:pt-419"),
            "es" => ("es-419", "MX", "MX:es-419"),
            _ => ("en-US", "US", "US:en"),
        };
        // when:7d keeps a broad query to the last week.
        return $"https://news.google.com/rss/search?q={Uri.EscapeDataString(query + " when:7d")}&hl={hl}&gl={gl}&ceid={ceid}";
    }
}
