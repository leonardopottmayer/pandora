using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// A subreddit's hot posts. Read from <c>hot.json</c> rather than <c>.rss</c>: only the JSON has the score the
/// minimum filters on. A post under the minimum is left out and comes in on a later fetch once it climbs.
/// Reddit refuses anonymous reads from many hosts (403): with an app's client id and secret in
/// <c>Pandora:Radar:Reddit</c> the reads go through the official API (<c>oauth.reddit.com</c>) with an app-only token.
/// Searches (R4) read <c>search.json</c>, newest first over the last week.
/// </summary>
internal sealed partial class RedditPlugin(HttpClient http, IOptions<RadarOptions>? options = null) : IRadarPlugin
{
    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static (string Token, DateTimeOffset ExpiresAt)? _token;

    private readonly RadarRedditOptions _reddit = options?.Value.Reddit ?? new();

    public const string SubredditKey = "subreddit";
    public const string MinScoreKey = "minScore";

    public string Key => "reddit";

    public bool CanFollow => true;

    public bool CanSearch => true;

    public IReadOnlyList<PluginField> Fields { get; } =
    [
        new(SubredditKey, "radar.fields.subreddit", "text", true),
        new(MinScoreKey, "radar.fields.minScore", "number", false, Default: "50"),
    ];

    public bool Recognizes(string input) => Subreddit(input) is not null && (input.Contains("reddit.com", StringComparison.OrdinalIgnoreCase) || input.StartsWith("r/", StringComparison.Ordinal));

    public async Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        if (Subreddit(values.GetValueOrDefault(SubredditKey) ?? string.Empty) is not { } name) return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);
        var minScore = int.TryParse(values.GetValueOrDefault(MinScoreKey), out var score) && score >= 0 ? score : 50;
        // Read once, so a subreddit that does not exist fails here.
        await GetAsync($"/r/{name}/about.json", ct);
        return Result<ResolvedSource>.Success(new ResolvedSource(
            new Dictionary<string, string> { [SubredditKey] = name, [MinScoreKey] = minScore.ToString() }, $"r/{name}", "https://www.reddit.com/favicon.ico"));
    }

    public async Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default)
    {
        var minScore = int.TryParse(config.GetValueOrDefault(MinScoreKey), out var score) ? score : 0;
        var body = await GetAsync($"/r/{config[SubredditKey]}/hot.json?limit=50&raw_json=1", ct);
        return new FetchResult(Parse(body, minScore), null);
    }

    public async Task<FetchResult> SearchAsync(string query, string? language, string? state, CancellationToken ct = default)
    {
        var body = await GetAsync($"/search.json?q={Uri.EscapeDataString(query)}&sort=new&t=week&limit=50&raw_json=1&type=link", ct);
        return new FetchResult(Parse(body, 0), null);
    }

    private async Task<string> GetAsync(string path, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_reddit.ClientId)) return await FeedHttp.GetStringAsync(http, "https://www.reddit.com" + path, ct);

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://oauth.reddit.com" + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(ct));
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    // ponytail: one app token for the process, renewed a minute before it ends; Reddit allows 100 calls a minute per app.
    private async Task<string> TokenAsync(CancellationToken ct)
    {
        await TokenLock.WaitAsync(ct);
        try
        {
            if (_token is { } t && t.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1)) return t.Token;
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.reddit.com/api/v1/access_token")
            {
                Content = new FormUrlEncodedContent([new("grant_type", "client_credentials")]),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_reddit.ClientId}:{_reddit.ClientSecret}")));
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var token = doc.RootElement.GetProperty("access_token").GetString()!;
            _token = (token, DateTimeOffset.UtcNow.AddSeconds(doc.RootElement.GetProperty("expires_in").GetInt32()));
            return token;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    internal static IReadOnlyList<FetchedItem> Parse(string json, int minScore)
    {
        using var doc = JsonDocument.Parse(json);
        var items = new List<FetchedItem>();
        foreach (var child in doc.RootElement.GetProperty("data").GetProperty("children").EnumerateArray())
        {
            var d = child.GetProperty("data");
            if (d.TryGetProperty("stickied", out var sticky) && sticky.GetBoolean()) continue;
            var points = d.GetProperty("score").GetInt32();
            if (points < minScore) continue;

            var permalink = "https://www.reddit.com" + d.GetProperty("permalink").GetString();
            var isSelf = d.TryGetProperty("is_self", out var self) && self.GetBoolean();
            var text = d.TryGetProperty("selftext", out var t) ? t.GetString() : null;
            var thumbnail = d.TryGetProperty("thumbnail", out var th) && th.GetString() is { } thumb && thumb.StartsWith("http", StringComparison.Ordinal) ? thumb : null;
            items.Add(new FetchedItem(
                d.GetProperty("name").GetString()!,
                // A link post is about its link; the comments stay one click away in the source.
                isSelf ? permalink : d.GetProperty("url").GetString() ?? permalink,
                d.GetProperty("title").GetString() ?? permalink,
                d.TryGetProperty("author", out var a) ? "u/" + a.GetString() : null,
                DateTimeOffset.FromUnixTimeSeconds((long)d.GetProperty("created_utc").GetDouble()),
                HtmlText.Cut(string.IsNullOrWhiteSpace(text) ? null : text, FeedParser.ExcerptLength),
                string.IsNullOrWhiteSpace(text) ? null : text,
                thumbnail,
                new ItemExtra(Points: points, Comments: d.TryGetProperty("num_comments", out var c) ? c.GetInt32() : null)));
        }
        return items;
    }

    /// <summary>The subreddit's name from <c>r/name</c>, a reddit.com URL or the bare name.</summary>
    internal static string? Subreddit(string input)
    {
        var path = input.Trim();
        if (path.Contains("reddit.com", StringComparison.OrdinalIgnoreCase))
            path = Uri.TryCreate(path.Contains("://", StringComparison.Ordinal) ? path : "https://" + path, UriKind.Absolute, out var uri) ? uri.AbsolutePath : string.Empty;
        return Name().Match(path.Trim('/')) is { Success: true } m ? m.Groups[1].Value : null;
    }

    [GeneratedRegex(@"^(?:r/)?([A-Za-z0-9_]{2,21})(?:/.*)?$")]
    private static partial Regex Name();
}
