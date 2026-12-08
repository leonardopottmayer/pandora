using System.Text.Json;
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

/// <summary>A board's items as an agent reads them: plain text, common fields, the fill color.</summary>
public sealed record BoardItemsTextDto(Guid BoardId, string Name, int Version, IReadOnlyList<BoardItemTextDto> Items);

/// <param name="Shape">The shape's library name; null for other types.</param>
public sealed record BoardItemTextDto(
    string Id, string Type, string? Shape, double X, double Y, double W, double H, double Rotation, string Text, string? Fill);
