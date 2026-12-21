using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// A YouTube channel, through its public feed (<c>feeds/videos.xml?channel_id=</c>). The channel id is read once
/// from the channel page. The feed says nothing of Shorts or lives, so the fetch also reads the channel's Shorts
/// (<c>UUSH…</c>) and lives (<c>UULV…</c>) playlists and marks the videos found there.
/// Searches (R4, D5) use the Data API's <c>search.list</c> with the Pandora key (<c>Pandora:Radar:YouTube:ApiKey</c>);
/// a search costs 100 of the ~10,000 daily units, so the process stops at <c>DailySearchLimit</c> searches a day.
/// </summary>
internal sealed partial class YouTubePlugin(HttpClient http, IOptions<RadarOptions>? options = null) : FeedPlugin(http), IRadarPlugin // re-implemented: FeedPlugin's mapping would keep the interface's CanSearch and SearchAsync
{
    private static readonly Lock QuotaLock = new();
    private static (DateOnly Day, int Count) _searches;

    private readonly RadarYouTubeOptions _youTube = options?.Value.YouTube ?? new();

    public const string ChannelIdKey = "channelId";

    public override string Key => "youtube";

    public override IReadOnlyList<PluginField> Fields { get; } = [new("channel", "radar.fields.channel", "text", true)];

    public override bool Recognizes(string input) =>
        input.StartsWith('@') || input.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) || input.Contains("youtu.be", StringComparison.OrdinalIgnoreCase);

    public override async Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        var input = Value(values, "channel");
        var id = ChannelId().Match(input) is { Success: true } direct ? direct.Value : null;
        string? name = null, icon = null;
        if (ChannelUrl(input) is { } url)
        {
            var page = await FeedHttp.GetStringAsync(Http, url, ct);
            id ??= PageChannelId().Match(page) is { Success: true } m ? m.Groups[1].Value : null;
            name = Meta(page, "og:title");
            icon = Meta(page, "og:image");
        }
        if (id is null) return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);

        var resolved = await ResolveFeedAsync(FeedUrl(id), name, icon, ct);
        return resolved.IsSuccess
            ? Result<ResolvedSource>.Success(resolved.Value! with
            {
                Config = new Dictionary<string, string>(resolved.Value.Config) { [ChannelIdKey] = id },
                Name = name ?? resolved.Value.Name,
            })
            : resolved;
    }

    public override async Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default)
    {
        var result = await base.FetchAsync(config, state, ct);
        if (result.Items.Count == 0 || !config.TryGetValue(ChannelIdKey, out var channelId)) return result;

        var shorts = await PlaylistIdsAsync("UUSH" + channelId[2..], ct);
        var lives = await PlaylistIdsAsync("UULV" + channelId[2..], ct);
        return result with
        {
            Items = [.. result.Items.Select(i => i with
            {
                Extra = i.Extra with { IsShort = shorts.Contains(i.ExternalId), IsLive = lives.Contains(i.ExternalId) },
            })],
        };
    }

    /// <summary>Only with the API key; without it YouTube is left out of topics.</summary>
    public bool CanSearch => !string.IsNullOrWhiteSpace(_youTube.ApiKey);

    /// <summary>The state is the time of the last search: the next one asks only for videos published after it.</summary>
    public async Task<FetchResult> SearchAsync(string query, string? language, string? state, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_youTube.ApiKey))
            throw new InvalidOperationException("YouTube search needs Pandora:Radar:YouTube:ApiKey.");
        // ponytail: in-memory count per process and UTC day; a restart forgets it, the API's own quota is the hard stop.
        lock (QuotaLock)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (_searches.Day != today) _searches = (today, 0);
            if (_searches.Count >= _youTube.DailySearchLimit)
                throw new InvalidOperationException("The daily YouTube search limit was reached; it resets at midnight UTC.");
            _searches.Count++;
        }

        var now = DateTimeOffset.UtcNow;
        var url = "https://www.googleapis.com/youtube/v3/search?part=snippet&type=video&order=date&maxResults=25"
            + $"&q={Uri.EscapeDataString(query)}&key={Uri.EscapeDataString(_youTube.ApiKey)}";
        if (!string.IsNullOrEmpty(language)) url += $"&relevanceLanguage={Uri.EscapeDataString(language.Split('-')[0])}";
        if (DateTimeOffset.TryParse(state, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var since))
            url += $"&publishedAfter={Uri.EscapeDataString(since.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture))}";
        var body = await FeedHttp.GetStringAsync(Http, url, ct);
        return new FetchResult(ParseSearch(body), now.ToString("O", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// A <c>search.list</c> answer → items. Its snippets carry no duration, so a Short is not known here.
    /// </summary>
    // ponytail: no Shorts mark on searched videos; videos.list (1 unit per 50 ids) would give durations if needed.
    internal static IReadOnlyList<FetchedItem> ParseSearch(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var items = new List<FetchedItem>();
        foreach (var e in doc.RootElement.GetProperty("items").EnumerateArray())
        {
            if (!e.GetProperty("id").TryGetProperty("videoId", out var idElement) || idElement.GetString() is not { } id) continue;
            var snippet = e.GetProperty("snippet");
            var description = WebUtility.HtmlDecode(snippet.TryGetProperty("description", out var d) ? d.GetString() : null);
            var thumbnail = snippet.TryGetProperty("thumbnails", out var th) && th.TryGetProperty("medium", out var m) ? m.GetProperty("url").GetString() : null;
            var live = snippet.TryGetProperty("liveBroadcastContent", out var l) ? l.GetString() : null;
            items.Add(new FetchedItem(
                id,
                $"https://www.youtube.com/watch?v={id}",
                WebUtility.HtmlDecode(snippet.GetProperty("title").GetString()) ?? id,
                snippet.TryGetProperty("channelTitle", out var c) ? c.GetString() : null,
                snippet.TryGetProperty("publishedAt", out var p) && p.TryGetDateTimeOffset(out var at) ? at : null,
                HtmlText.Cut(string.IsNullOrWhiteSpace(description) ? null : description, FeedParser.ExcerptLength),
                null,
                thumbnail,
                new ItemExtra(IsLive: live is "live" or "upcoming")));
        }
        return items;
    }

    internal static string FeedUrl(string channelId) => $"https://www.youtube.com/feeds/videos.xml?channel_id={channelId}";

    /// <summary>The video ids in a playlist's feed; empty when the channel has no such playlist (404).</summary>
    private async Task<HashSet<string>> PlaylistIdsAsync(string playlistId, CancellationToken ct)
    {
        using var response = await Http.GetAsync($"https://www.youtube.com/feeds/videos.xml?playlist_id={playlistId}", ct);
        if (!response.IsSuccessStatusCode) return [];
        var feed = FeedParser.Parse(FeedHttp.ParseXml(await response.Content.ReadAsStringAsync(ct)));
        return [.. feed.Items.Select(i => i.ExternalId)];
    }

    /// <summary>The channel page for a URL or an <c>@handle</c>; null for a bare channel id.</summary>
    internal static string? ChannelUrl(string input)
    {
        if (input.StartsWith('@')) return $"https://www.youtube.com/{input.Split('/')[0]}";
        if (AsUri(input) is not { } uri || !uri.Host.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase)) return null;
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        // /@handle/videos, /channel/UC…/featured, /c/name: keep the part that names the channel.
        return segments.Length switch
        {
            0 => null,
            _ when segments[0].StartsWith('@') => $"https://www.youtube.com/{segments[0]}",
            >= 2 when segments[0] is "channel" or "c" or "user" => $"https://www.youtube.com/{segments[0]}/{segments[1]}",
            _ => null,
        };
    }

    private static string? Meta(string html, string property) =>
        MetaTag().Matches(html).FirstOrDefault(m => m.Groups["p"].Value == property) is { } m ? WebUtility.HtmlDecode(m.Groups["c"].Value) : null;

    [GeneratedRegex(@"\bUC[\w-]{22}\b")]
    private static partial Regex ChannelId();

    [GeneratedRegex(@"(?:""channelId""|""externalId""|itemprop=""identifier"" content=)\s*[:=]?\s*""(UC[\w-]{22})""")]
    private static partial Regex PageChannelId();

    [GeneratedRegex(@"<meta\s+property=""(?<p>og:[a-z]+)""\s+content=""(?<c>[^""]*)""", RegexOptions.IgnoreCase)]
    private static partial Regex MetaTag();
}
