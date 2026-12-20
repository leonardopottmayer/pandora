using System.Globalization;
using System.Xml.Linq;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>A parsed RSS 2.0, RSS 1.0 (RDF) or Atom feed.</summary>
internal sealed record ParsedFeed(string? Title, string? ImageUrl, string? Language, IReadOnlyList<FetchedItem> Items);

/// <summary>Reads RSS and Atom with LINQ to XML, including the Media RSS and YouTube extensions.</summary>
internal static class FeedParser
{
    public const int ExcerptLength = 400;

    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace Media = "http://search.yahoo.com/mrss/";
    private static readonly XNamespace Content = "http://purl.org/rss/1.0/modules/content/";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Rss1 = "http://purl.org/rss/1.0/";
    private static readonly XNamespace YouTube = "http://www.youtube.com/xml/schemas/2015";

    public static bool LooksLikeFeed(XDocument doc) =>
        doc.Root?.Name.LocalName is "rss" or "feed" or "RDF";

    public static ParsedFeed Parse(XDocument doc)
    {
        var root = doc.Root ?? throw new FormatException("Empty feed.");
        return root.Name.LocalName switch
        {
            "feed" => ParseAtom(root),
            "rss" or "RDF" => ParseRss(root),
            _ => throw new FormatException($"Not a feed: <{root.Name.LocalName}>."),
        };
    }

    private static ParsedFeed ParseAtom(XElement feed)
    {
        var language = (string?)feed.Attribute(XNamespace.Xml + "lang");
        var items = feed.Elements(Atom + "entry").Select(e =>
        {
            var link = e.Elements(Atom + "link").FirstOrDefault(l => (string?)l.Attribute("rel") is null or "alternate");
            var url = (string?)link?.Attribute("href") ?? string.Empty;
            var group = e.Element(Media + "group");
            var content = (string?)e.Element(Atom + "content");
            var summary = (string?)e.Element(Atom + "summary") ?? (string?)group?.Element(Media + "description");
            var thumbnail = (string?)(group?.Element(Media + "thumbnail") ?? e.Element(Media + "thumbnail"))?.Attribute("url")
                ?? HtmlText.FirstImage(content ?? summary);
            var plainContent = HtmlText.ToPlain(content);
            return new FetchedItem(
                (string?)e.Element(YouTube + "videoId") ?? (string?)e.Element(Atom + "id") ?? url,
                url,
                HtmlText.ToPlain((string?)e.Element(Atom + "title")) ?? url,
                (string?)e.Element(Atom + "author")?.Element(Atom + "name"),
                Date((string?)e.Element(Atom + "published") ?? (string?)e.Element(Atom + "updated")),
                HtmlText.Cut(HtmlText.ToPlain(summary) ?? plainContent, ExcerptLength),
                plainContent,
                thumbnail,
                new ItemExtra(Language: language));
        }).Where(i => i.Url.Length > 0).ToList();

        var logo = (string?)feed.Element(Atom + "logo") ?? (string?)feed.Element(Atom + "icon");
        return new ParsedFeed(HtmlText.ToPlain((string?)feed.Element(Atom + "title")), logo, language, items);
    }

    private static ParsedFeed ParseRss(XElement root)
    {
        // RSS 2.0 has <channel><item>; RSS 1.0 (RDF) has <channel> and the <item>s beside it, in its own namespace.
        var ns = root.Name.LocalName == "RDF" ? Rss1 : XNamespace.None;
        var channel = root.Element(ns + "channel");
        var language = (string?)channel?.Element(ns + "language") ?? (string?)channel?.Element(Dc + "language");
        var entries = root.Name.LocalName == "RDF" ? root.Elements(ns + "item") : channel?.Elements("item") ?? [];

        var items = entries.Select(e =>
        {
            var url = ((string?)e.Element(ns + "link"))?.Trim() ?? string.Empty;
            var guid = (string?)e.Element("guid");
            if (url.Length == 0 && guid is not null && guid.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = guid;
            var content = (string?)e.Element(Content + "encoded");
            var description = (string?)e.Element(ns + "description");
            var thumbnail = (string?)(e.Element(Media + "thumbnail") ?? e.Element(Media + "content")?.Element(Media + "thumbnail"))?.Attribute("url")
                ?? (string?)e.Elements(Media + "content").FirstOrDefault(m => ((string?)m.Attribute("medium") ?? (string?)m.Attribute("type") ?? "").StartsWith("image"))?.Attribute("url")
                ?? (string?)e.Elements("enclosure").FirstOrDefault(m => ((string?)m.Attribute("type") ?? "").StartsWith("image"))?.Attribute("url")
                ?? HtmlText.FirstImage(content ?? description);
            var plainContent = HtmlText.ToPlain(content);
            return new FetchedItem(
                guid ?? url,
                url,
                HtmlText.ToPlain((string?)e.Element(ns + "title")) ?? url,
                (string?)e.Element(Dc + "creator") ?? (string?)e.Element("author"),
                Date((string?)e.Element("pubDate") ?? (string?)e.Element(Dc + "date")),
                HtmlText.Cut(HtmlText.ToPlain(description) ?? plainContent, ExcerptLength),
                plainContent,
                thumbnail,
                new ItemExtra(Language: language));
        }).Where(i => i.Url.Length > 0).ToList();

        var image = (string?)channel?.Element(ns + "image")?.Element(ns + "url");
        return new ParsedFeed(HtmlText.ToPlain((string?)channel?.Element(ns + "title")), image, language, items);
    }

    /// <summary>RFC 822 (RSS) or ISO 8601 (Atom); null when neither parses.</summary>
    internal static DateTimeOffset? Date(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        value = value.Trim();
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)) return parsed.ToUniversalTime();

        // RFC 822 with a named zone ("GMT", "EST") that .NET does not read: drop the zone and take it as UTC.
        var space = value.LastIndexOf(' ');
        var withoutZone = space > 0 ? value[..space] : value;
        string[] formats = ["ddd, d MMM yyyy HH:mm:ss", "d MMM yyyy HH:mm:ss", "ddd, d MMM yyyy HH:mm"];
        return DateTimeOffset.TryParseExact(withoutZone, formats,
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out parsed) ? parsed.ToUniversalTime() : null;
    }
}
