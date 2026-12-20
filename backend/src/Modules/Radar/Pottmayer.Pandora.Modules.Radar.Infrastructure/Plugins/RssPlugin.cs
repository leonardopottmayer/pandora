using System.Net;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>Any RSS or Atom feed: its URL, or a site's URL whose page links one with <c>&lt;link rel="alternate"&gt;</c>.</summary>
internal sealed partial class RssPlugin(HttpClient http) : FeedPlugin(http)
{
    public const string PluginKey = "rss";

    public override string Key => PluginKey;

    public override IReadOnlyList<PluginField> Fields { get; } = [new("url", "radar.fields.feedUrl", "text", true)];

    public override bool Recognizes(string input) => AsUri(input) is not null;

    public override async Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        if (AsUri(Value(values, "url")) is not { } uri) return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);

        var body = await FeedHttp.GetStringAsync(Http, uri.ToString(), ct);
        var icon = $"{uri.Scheme}://{uri.Host}/favicon.ico";
        if (body.TrimStart().StartsWith('<') && IsFeed(body)) return await ResolveFeedAsync(uri.ToString(), uri.Host, icon, ct);

        // A page: the feed it announces, else the paths blogs usually serve one at (WordPress has no link on some themes).
        if (AlternateLink().Match(body) is { Success: true } link)
            return await ResolveFeedAsync(new Uri(uri, WebUtility.HtmlDecode(link.Groups["href"].Value)).ToString(), uri.Host, icon, ct);
        var page = uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
        foreach (var guess in Guesses)
        {
            var found = await ResolveFeedAsync(new Uri(page, guess).ToString(), uri.Host, icon, ct);
            if (found.IsSuccess) return found;
        }
        return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);
    }

    // ponytail: a few well-known paths, relative to the page; parse <a href> links to feeds if a site needs more.
    private static readonly string[] Guesses = ["feed/", "rss.xml", "atom.xml", "feed.xml", "index.xml", "/feed/", "/rss.xml"];

    private static bool IsFeed(string body)
    {
        try { return FeedParser.LooksLikeFeed(FeedHttp.ParseXml(body)); }
        catch (System.Xml.XmlException) { return false; }
    }

    [GeneratedRegex(@"<link\b(?=[^>]*\brel\s*=\s*[""']alternate[""'])(?=[^>]*\btype\s*=\s*[""']application/(rss|atom)\+xml[""'])[^>]*\bhref\s*=\s*[""'](?<href>[^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex AlternateLink();
}
