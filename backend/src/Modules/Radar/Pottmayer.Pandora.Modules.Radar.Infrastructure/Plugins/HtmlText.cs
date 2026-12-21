using System.Net;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>HTML to plain text for excerpts and the AI: blocks become line breaks, tags go, entities are decoded.</summary>
// ponytail: regex, not a parser; good for feed bodies and article pages, swap for a DOM parser if a site breaks it.
internal static partial class HtmlText
{
    public static string? ToPlain(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var text = Hidden().Replace(html, " ");
        text = LineBreak().Replace(text, "\n");
        text = Blocks().Replace(text, "\n\n");
        text = Tags().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = Spaces().Replace(text, " ");
        text = AroundLines().Replace(text, "\n");
        text = Lines().Replace(text, "\n\n").Trim();
        return text.Length == 0 ? null : text;
    }

    public static string? Cut(string? text, int max)
    {
        if (text is null || text.Length <= max) return text;
        var space = text.LastIndexOf(' ', max - 1);
        return text[..(space > 0 ? space : max)] + "…";
    }

    /// <summary>The first <c>&lt;img src&gt;</c> of a body, for a thumbnail when the feed names none.</summary>
    public static string? FirstImage(string? html) => html is null ? null : Image().Match(html) is { Success: true } m ? WebUtility.HtmlDecode(m.Groups[1].Value) : null;

    [GeneratedRegex(@"<(script|style|noscript|svg|head)\b.*?</\1\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Hidden();

    [GeneratedRegex(@"<\s*br\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();

    [GeneratedRegex(@"<\s*/?\s*(p|div|li|ul|ol|h[1-6]|tr|table|blockquote|pre|figure|section|article)\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Blocks();

    [GeneratedRegex(@" *\n *")]
    private static partial Regex AroundLines();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"[ \t\r\f\v\u00a0]+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex Lines();

    [GeneratedRegex(@"<img\b[^>]*?\bsrc\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex Image();
}
