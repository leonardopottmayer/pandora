using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>
/// A fetched item (rdr004), stored once per user and keyed by the hash of its canonical URL; the radars it
/// is in are <see cref="RadarItem"/>s.
/// </summary>
public sealed class Item : AggregateRoot<Guid>
{
    public const int TitleMaxLength = 500;
    public const int ExcerptMaxLength = 1000;
    public const int AuthorMaxLength = 200;

    public Guid UserId { get; private set; }
    public string Plugin { get; private set; } = string.Empty;
    public string ExternalId { get; private set; } = string.Empty;
    public string Url { get; private set; } = string.Empty;
    public string UrlHash { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Author { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public string? Excerpt { get; private set; }
    public string? Content { get; private set; }
    public DateTimeOffset? ContentFetchedAt { get; private set; }
    public string? ThumbnailUrl { get; private set; }
    public ItemExtra Extra { get; private set; } = ItemExtra.None;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Item() { }

    public static Item Create(Guid userId, string plugin, string url, string urlHash, FetchedItem fetched, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, Plugin = plugin, ExternalId = Cut(fetched.ExternalId, 500)!, Url = url, UrlHash = urlHash,
            Title = Cut(fetched.Title, TitleMaxLength) ?? url, Author = Cut(fetched.Author, AuthorMaxLength), PublishedAt = fetched.PublishedAt,
            Excerpt = Cut(fetched.Excerpt, ExcerptMaxLength), Content = fetched.Content,
            ContentFetchedAt = fetched.Content is null ? null : timeProvider.GetUtcNow(),
            ThumbnailUrl = fetched.ThumbnailUrl, Extra = fetched.Extra, CreatedAt = timeProvider.GetUtcNow(),
        };

    /// <summary>The text the cheap filter and the word lists read.</summary>
    public string SearchText => $"{Title}\n{Excerpt}";

    private static string? Cut(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim() is var v && v.Length > max ? v[..max] : value.Trim();

    /// <summary>The page's text, read for the quality step when the feed brought only an excerpt.</summary>
    public void SetContent(string content, DateTimeOffset now) => (Content, ContentFetchedAt, UpdatedAt) = (content, now, now);
}
