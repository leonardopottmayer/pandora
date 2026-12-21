using System.Net.Http.Headers;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>R5: <c>subscriptions?mine=true</c> of the YouTube Data API, page by page (50 each), as <c>youtube</c> sources.</summary>
internal sealed class YouTubeSubscriptions(HttpClient http) : IYouTubeSubscriptions
{
    public const string Scope = "https://www.googleapis.com/auth/youtube.readonly";
    private const int MaxPages = 20; // 1,000 channels

    public async Task<IReadOnlyList<ResolvedSource>> ListAsync(string accessToken, CancellationToken ct = default)
    {
        var channels = new List<ResolvedSource>();
        string? page = null;
        for (var n = 0; n < MaxPages; n++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                "https://www.googleapis.com/youtube/v3/subscriptions?mine=true&part=snippet&maxResults=50" + (page is null ? "" : $"&pageToken={Uri.EscapeDataString(page)}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            (var found, page) = Parse(await response.Content.ReadAsStringAsync(ct));
            channels.AddRange(found);
            if (page is null) break;
        }
        return channels;
    }

    internal static (IReadOnlyList<ResolvedSource> Channels, string? NextPage) Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var channels = new List<ResolvedSource>();
        foreach (var item in doc.RootElement.GetProperty("items").EnumerateArray())
        {
            var snippet = item.GetProperty("snippet");
            if (snippet.GetProperty("resourceId").GetProperty("channelId").GetString() is not { } id) continue;
            var icon = snippet.TryGetProperty("thumbnails", out var t) && t.TryGetProperty("default", out var d) ? d.GetProperty("url").GetString() : null;
            channels.Add(new ResolvedSource(
                new Dictionary<string, string> { [FeedPlugin.FeedUrlKey] = YouTubePlugin.FeedUrl(id), [YouTubePlugin.ChannelIdKey] = id },
                snippet.GetProperty("title").GetString() ?? id, icon));
        }
        return (channels, doc.RootElement.TryGetProperty("nextPageToken", out var next) ? next.GetString() : null);
    }
}
