using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// A page's main text: the <c>&lt;article&gt;</c>, else <c>&lt;main&gt;</c>, else the body without navigation,
/// header, footer and asides. Same limits as the feeds (20 s, 5 MB).
/// </summary>
// ponytail: tag-based, not a readability algorithm; enough for blogs and news sites, add scoring of blocks if pages come out noisy.
internal sealed partial class ContentReader(HttpClient http) : IContentReader
{
    /// <summary>Below this the page is a teaser, a paywall or an app shell: the excerpt is as good.</summary>
    public const int MinLength = 300;

    public async Task<string?> ReadAsync(string url, CancellationToken ct = default)
    {
        string html;
        try
        {
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType is not ("text/html" or "application/xhtml+xml"))
                return null;
            html = await FeedHttp.ReadCappedAsync(response, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
        return Extract(html);
    }

    internal static string? Extract(string html)
    {
        var part = Article().Match(html) is { Success: true } a ? a.Value
            : Main().Match(html) is { Success: true } m ? m.Value
            : Chrome().Replace(Body().Match(html) is { Success: true } b ? b.Value : html, " ");
        var text = HtmlText.ToPlain(part);
        return text is { Length: >= MinLength } ? text : null;
    }

    [GeneratedRegex(@"<article\b.*</article\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Article();

    [GeneratedRegex(@"<main\b.*?</main\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Main();

    [GeneratedRegex(@"<body\b.*</body\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Body();

    [GeneratedRegex(@"<(nav|header|footer|aside|form)\b.*?</\1\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Chrome();
}
