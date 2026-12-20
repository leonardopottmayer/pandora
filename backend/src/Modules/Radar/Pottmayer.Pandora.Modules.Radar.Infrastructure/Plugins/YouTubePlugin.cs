using System.Net;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// A YouTube channel, through its public feed (<c>feeds/videos.xml?channel_id=</c>). The channel id is read once
/// from the channel page. The feed says nothing of Shorts or lives, so the fetch also reads the channel's Shorts
/// (<c>UUSH…</c>) and lives (<c>UULV…</c>) playlists and marks the videos found there.
/// </summary>
internal sealed partial class YouTubePlugin(HttpClient http) : FeedPlugin(http)
{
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
