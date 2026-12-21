using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// What the feed-based plugins share: the config keeps the feed's URL under <see cref="FeedUrlKey"/>, and a fetch
/// is a conditional GET of it. A plugin only says how its input becomes a feed URL.
/// </summary>
internal abstract class FeedPlugin(HttpClient http) : IRadarPlugin
{
    public const string FeedUrlKey = "feedUrl";

    protected HttpClient Http { get; } = http;

    public abstract string Key { get; }

    public bool CanFollow => true;

    public abstract IReadOnlyList<PluginField> Fields { get; }

    public abstract bool Recognizes(string input);

    public abstract Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default);

    public virtual async Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default)
    {
        var (body, next) = await FeedHttp.GetAsync(Http, config[FeedUrlKey], state, ct);
        return body is null ? new FetchResult([], next) : new FetchResult(FeedParser.Parse(FeedHttp.ParseXml(body)).Items, next);
    }

    /// <summary>Reads the feed once to check it and take its title and image.</summary>
    protected async Task<Result<ResolvedSource>> ResolveFeedAsync(string feedUrl, string? fallbackName, string? iconUrl, CancellationToken ct)
    {
        ParsedFeed feed;
        try
        {
            var doc = FeedHttp.ParseXml(await FeedHttp.GetStringAsync(Http, feedUrl, ct));
            if (!FeedParser.LooksLikeFeed(doc)) return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);
            feed = FeedParser.Parse(doc);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Xml.XmlException or FormatException)
        {
            return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);
        }
        return Result<ResolvedSource>.Success(new ResolvedSource(
            new Dictionary<string, string> { [FeedUrlKey] = feedUrl }, feed.Title ?? fallbackName ?? feedUrl, iconUrl ?? feed.ImageUrl));
    }

    protected static string Value(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var v) ? v.Trim() : string.Empty;

    protected static Uri? AsUri(string input) =>
        Uri.TryCreate(input.Contains("://", StringComparison.Ordinal) ? input : "https://" + input, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https" && uri.Host.Contains('.') ? uri : null;
}
