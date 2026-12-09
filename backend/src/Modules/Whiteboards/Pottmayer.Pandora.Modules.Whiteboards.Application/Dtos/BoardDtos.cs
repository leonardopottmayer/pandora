using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;

/// <summary>A board in the list, without its document.</summary>
public sealed record BoardSummaryDto(Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt)
{
    public static BoardSummaryDto From(Board b) => new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt);
}

/// <summary>A board with its document (spec §4) and the version a save must name.</summary>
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

/// <summary>The version a board's document reached after a change.</summary>
public sealed record BoardVersionDto(int Version);

/// <summary>The ids of the items added and the version the document reached.</summary>
public sealed record BoardItemsAddedDto(IReadOnlyList<string> Ids, int Version);

/// <summary>The ids removed (those asked for and the connectors attached to them) and the version the document reached.</summary>
public sealed record BoardItemsDeletedDto(IReadOnlyList<string> Ids, int Version);

/// <summary>A board's items as an agent reads them: common fields, the text (exact and plain), fill and alignment.</summary>
public sealed record BoardItemsTextDto(Guid BoardId, string Name, int Version, IReadOnlyList<BoardItemTextDto> Items);

/// <param name="Shape">The shape's library name; null for other types.</param>
/// <param name="Text">The rich-text blocks as stored; null when the item holds no text.</param>
/// <param name="PlainText">The same text without marks, lists as <c>- </c> and <c>1. </c>.</param>
/// <param name="X">Null for a connector, which has no place of its own (likewise Y, W, H and Rotation).</param>
/// <param name="From">A connector's ends, as stored: <c>{ item, anchor }</c> or <c>{ x, y }</c>; null for other types.</param>
/// <param name="Style">A connector's line: stroke, strokeWidth, dash, startArrow, endArrow; null for other types.</param>
/// <param name="Label">A connector's label as stored, and <paramref name="PlainLabel"/> without marks.</param>
/// <param name="Image">An image's uploaded image id, and <paramref name="Name"/> its file name.</param>
/// <param name="PointCount">How many points a pen stroke has (its points are left out).</param>
public sealed record BoardItemTextDto(
    string Id, string Type, string? Shape, double? X, double? Y, double? W, double? H, double? Rotation, JsonNode? Text,
    string PlainText, string? Fill, string? Align, JsonNode? From = null, JsonNode? To = null, string? Routing = null,
    JsonNode? Style = null, JsonNode? Label = null, string? PlainLabel = null, string? Parent = null, string? Title = null,
    double? Order = null, string? Image = null, string? Name = null, int? PointCount = null);

/// <summary>An uploaded image: its id goes in an image item's <c>image</c> field.</summary>
public sealed record BoardImageDto(Guid Id, string Name, int Width, int Height)
{
    public static BoardImageDto From(BoardImage i) => new(i.Id, i.Name, i.Width, i.Height);
}

/// <summary>An image's bytes, to serve.</summary>
public sealed record BoardImageContentDto(string FileName, string ContentType, byte[] Content);
