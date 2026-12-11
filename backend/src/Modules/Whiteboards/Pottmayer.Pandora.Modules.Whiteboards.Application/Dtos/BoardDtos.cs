using System.Text.Json;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;

/// <summary>A board in the list, without its document; <paramref name="HasPicture"/> when the web took one (its thumbnail).</summary>
public sealed record BoardSummaryDto(
    Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, bool HasPicture = false)
{
    public static BoardSummaryDto From(Board b, bool hasPicture = false) =>
        new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt, hasPicture);
}

/// <summary>A board with its document and the <paramref name="Version"/> the next save must name.</summary>
public sealed record BoardDto(
    Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, int Version,
    JsonElement Document)
{
    public static BoardDto From(Board b, BoardContent c)
    {
        using var document = JsonDocument.Parse(c.Document);
        return new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt, c.Version,
            document.RootElement.Clone());
    }
}

/// <summary>The version a board's document reached after a save.</summary>
public sealed record BoardVersionDto(int Version);

/// <summary>An entry of a board's history, without its document.</summary>
public sealed record BoardHistoryEntryDto(
    long Number, DateTimeOffset CreatedAt, string Source, long? RestoredFrom, string? Name, int ItemCount)
{
    public static BoardHistoryEntryDto From(BoardVersionSummary v) =>
        new(v.Number, v.CreatedAt, v.Source.Value, v.RestoredFrom, v.Name, v.ItemCount);
}

/// <summary>An earlier state of a board with its document.</summary>
public sealed record BoardHistoryVersionDto(
    long Number, DateTimeOffset CreatedAt, string Source, long? RestoredFrom, string? Name, int ItemCount, JsonElement Document)
{
    public static BoardHistoryVersionDto From(BoardVersion v)
    {
        using var document = JsonDocument.Parse(v.Document);
        return new(v.Number, v.CreatedAt, v.Source.Value, v.RestoredFrom, v.Name, v.ItemCount, document.RootElement.Clone());
    }
}

/// <summary>
/// A board's last picture: PNG bytes, the document version it shows and the board's current one, and the board area it
/// covers, in board units.
/// </summary>
public sealed record BoardPictureDto(
    byte[] Content, int PictureVersion, int CurrentVersion, DateTimeOffset TakenAt, double X, double Y, double W, double H);

/// <summary>
/// A template the user saved, with its document: the new-board gallery draws its preview from it.
/// </summary>
public sealed record UserTemplateDto(Guid Id, string Name, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, JsonElement Document)
{
    public static UserTemplateDto From(UserTemplate t)
    {
        using var document = JsonDocument.Parse(t.Document);
        var root = document.RootElement.Clone();
        var count = root.TryGetProperty("items", out var items) ? items.GetArrayLength() : 0;
        return new(t.Id, t.Name, count, t.CreatedAt, t.UpdatedAt, root);
    }
}

/// <summary>An uploaded image: its id goes in an image item's data.</summary>
public sealed record BoardImageDto(Guid Id, string Name, int Width, int Height)
{
    public static BoardImageDto From(BoardImage i) => new(i.Id, i.Name, i.Width, i.Height);
}

/// <summary>An image's bytes, to serve.</summary>
public sealed record BoardImageContentDto(string FileName, string ContentType, byte[] Content);
