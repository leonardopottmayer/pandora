using System.Text.Json;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// Hacker News through the Algolia API (R4): follow the front page above a minimum of points, or search stories by term.
/// A front-page story under the minimum is left out and comes in on a later fetch once it climbs.
/// </summary>
internal sealed class HackerNewsPlugin(HttpClient http) : IRadarPlugin
{
    public const string MinPointsKey = "minPoints";
    private const string Api = "https://hn.algolia.com/api/v1/search_by_date";

    public string Key => "hacker-news";

    public bool CanFollow => true;

    public bool CanSearch => true;

    public IReadOnlyList<PluginField> Fields { get; } = [new(MinPointsKey, "radar.fields.minPoints", "number", false, Default: "100")];

    public bool Recognizes(string input) => input.Contains("news.ycombinator.com", StringComparison.OrdinalIgnoreCase);

    public Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        var minPoints = int.TryParse(values.GetValueOrDefault(MinPointsKey), out var points) && points >= 0 ? points : 100;
        return Task.FromResult(Result<ResolvedSource>.Success(new ResolvedSource(
            new Dictionary<string, string> { [MinPointsKey] = minPoints.ToString() }, "Hacker News", "https://news.ycombinator.com/favicon.ico")));
    }

    public async Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default)
    {
        var minPoints = int.TryParse(config.GetValueOrDefault(MinPointsKey), out var points) ? points : 0;
        return new FetchResult(Parse(await FeedHttp.GetStringAsync(http, $"{Api}?tags=front_page&hitsPerPage=50", ct), minPoints), null);
    }

    public async Task<FetchResult> SearchAsync(string query, string? language, string? state, CancellationToken ct = default) =>
        new(Parse(await FeedHttp.GetStringAsync(http, $"{Api}?tags=story&hitsPerPage=50&query={Uri.EscapeDataString(Phrase(query))}", ct), 0), null);

    /// <summary>
    /// Algolia matches loose words by prefix and typo, so ".NET 10" finds "network" and "10^20"; a
    /// quoted phrase keeps the topic's words together. A query that already has quotes is left as typed.
    /// </summary>
    internal static string Phrase(string query) =>
        query.Contains('"') ? query : $"\"{query.Trim()}\"";

    internal static IReadOnlyList<FetchedItem> Parse(string json, int minPoints)
    {
        using var doc = JsonDocument.Parse(json);
        var items = new List<FetchedItem>();
        foreach (var hit in doc.RootElement.GetProperty("hits").EnumerateArray())
        {
            var points = hit.TryGetProperty("points", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 0;
            if (points < minPoints || hit.GetProperty("title").GetString() is not { } title) continue;
            var id = hit.GetProperty("objectID").GetString()!;
            var discussion = $"https://news.ycombinator.com/item?id={id}";
            var text = HtmlText.ToPlain(hit.TryGetProperty("story_text", out var s) ? s.GetString() : null);
            items.Add(new FetchedItem(
                id,
                hit.TryGetProperty("url", out var u) && u.GetString() is { Length: > 0 } url ? url : discussion,
                title,
                hit.TryGetProperty("author", out var a) ? a.GetString() : null,
                DateTimeOffset.FromUnixTimeSeconds(hit.GetProperty("created_at_i").GetInt64()),
                HtmlText.Cut(text, FeedParser.ExcerptLength),
                text,
                null,
                new ItemExtra(Points: points, Comments: hit.TryGetProperty("num_comments", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetInt32() : null)));
        }
        return items;
    }
}
