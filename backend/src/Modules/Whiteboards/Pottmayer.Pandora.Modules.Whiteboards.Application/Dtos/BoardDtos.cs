using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;

/// <summary>A board in the list, without its document; <paramref name="HasPicture"/> when the web took one (its thumbnail).</summary>
public sealed record BoardSummaryDto(
    Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, bool HasPicture = false)
{
    public static BoardSummaryDto From(Board b) =>
        new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt, b.PictureStorageKey is not null);
}

/// <summary>
/// A template a board can start from: a built-in one (<paramref name="Id"/> its name, as <c>kanban</c>) or one of the
/// user's (<paramref name="Id"/> the template board's id).
/// </summary>
public sealed record BoardTemplateDto(string Id, string Name, bool BuiltIn, int ItemCount, bool HasPicture, DateTimeOffset? UpdatedAt);

/// <summary>
/// A board's last picture (spec Q6 D1): PNG bytes, the document version it shows and the board's current one, and the
/// board area it covers (board units).
/// </summary>
public sealed record BoardPictureDto(
    byte[] Content, string ContentType, int PictureVersion, int CurrentVersion, DateTimeOffset TakenAt, double X, double Y, double W, double H);

/// <summary>A board with its document (spec §4) and the version a save must name.</summary>
public sealed record BoardDto(
    Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, int Version,
    JsonElement Document, string Kind = Board.KindBoard, int? PictureVersion = null)
{
    public static BoardDto From(Board b, BoardContent c)
    {
        using var document = JsonDocument.Parse(c.Document);
        return new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt, c.Version,
            document.RootElement.Clone(), b.Kind, b.PictureVersion);
    }
}

/// <summary>The version a board's document reached after a change.</summary>
public sealed record BoardVersionDto(int Version);

/// <summary>An entry of a board's history (W8), without its document.</summary>
public sealed record BoardHistoryEntryDto(
    long Number, DateTimeOffset CreatedAt, string Source, long? RestoredFrom, string? Name, int ItemCount)
{
    public static BoardHistoryEntryDto From(BoardVersionSummary v) =>
        new(v.Number, v.CreatedAt, v.Source, v.RestoredFrom, v.Name, v.ItemCount);
}

/// <summary>An earlier state of a board with its document.</summary>
public sealed record BoardHistoryVersionDto(
    long Number, DateTimeOffset CreatedAt, string Source, long? RestoredFrom, string? Name, int ItemCount, JsonElement Document)
{
    public static BoardHistoryVersionDto From(BoardVersion v)
    {
        using var document = JsonDocument.Parse(v.Document);
        return new(v.Number, v.CreatedAt, v.Source, v.RestoredFrom, v.Name, v.ItemCount, document.RootElement.Clone());
    }
}

/// <summary>The ids of the items added and the version the document reached.</summary>
public sealed record BoardItemsAddedDto(IReadOnlyList<string> Ids, int Version);

/// <summary>The ids removed (those asked for and the connectors attached to them) and the version the document reached.</summary>
public sealed record BoardItemsDeletedDto(IReadOnlyList<string> Ids, int Version);

/// <summary>
/// A board's items as an agent reads them: common fields, the text (exact and plain), fill and alignment; and
/// <paramref name="Board"/>, the board's own settings as stored (background, view), null when it has none.
/// </summary>
public sealed record BoardItemsTextDto(
    Guid BoardId, string Name, int Version, IReadOnlyList<BoardItemTextDto> Items, JsonNode? Board = null);

/// <param name="Shape">The shape's library name; null for other types.</param>
/// <param name="Text">The rich-text blocks as stored; null when the item holds no text.</param>
/// <param name="PlainText">The same text without marks, lists as <c>- </c> and <c>1. </c>; a shape's sections follow, one per line as <c>key: text</c>.</param>
/// <param name="Sections">A shape's other texts by section (a UML class's attributes and methods…), as stored.</param>
/// <param name="Lanes">A swimlane's lanes, <c>{ title, size }</c> (sizes relative to each other), and <paramref name="Direction"/>.</param>
/// <param name="X">Null for a connector, which has no place of its own (likewise Y, W, H and Rotation).</param>
/// <param name="From">A connector's ends, as stored: <c>{ item, anchor }</c> or <c>{ x, y }</c>; null for other types.</param>
/// <param name="Style">The item's style as stored: a connector's line (stroke, strokeWidth, dash, startArrow, endArrow), a box's fill,
/// stroke, fillOpacity, fontSize, align, valign and font; null for groups.</param>
/// <param name="Locked">True when the item is locked in the web (W1 D2); null otherwise.</param>
/// <param name="Label">A connector's label as stored, and <paramref name="PlainLabel"/> without marks.</param>
/// <param name="Image">An image's uploaded image id, and <paramref name="Name"/> its file name.</param>
/// <param name="PointCount">How many points a pen stroke has (its points are left out).</param>
/// <param name="Waypoints">A connector's bends as stored, <c>x1, y1, x2, y2, …</c> in board units (W2 D2); null when it has none.</param>
/// <param name="TreeParent">A tree node's parent node (W3), <paramref name="TreeLayout"/> a root's layout, <paramref name="Collapsed"/> true when
/// its descendants are hidden; null otherwise.</param>
/// <param name="Icon">An icon item's icon, <c>lucide:name</c> or <c>simple:name</c> (W4); null for other types.</param>
/// <param name="Link">Where the item links (W5): a URL or <c>item:{id}</c>; <paramref name="Layer"/> the layer it is on; null when none.</param>
/// <param name="Code">A code block's code and <paramref name="Language"/> (W6); null for other types.</param>
/// <param name="Cells">A grid's rows of cells <c>{ text, fill }</c> as stored, <paramref name="Columns"/> its column widths (proportions)
/// and <paramref name="Header"/> true when its first row is a header (W6); its title is <paramref name="Title"/>.</param>
/// <param name="Back">A flip card's back as stored, its front being <paramref name="Text"/>; <paramref name="Flipped"/> true when the back shows (W6).</param>
public sealed record BoardItemTextDto(
    string Id, string Type, string? Shape, double? X, double? Y, double? W, double? H, double? Rotation, JsonNode? Text,
    string PlainText, string? Fill, string? Align, JsonNode? From = null, JsonNode? To = null, string? Routing = null,
    JsonNode? Style = null, JsonNode? Label = null, string? PlainLabel = null, string? Parent = null, string? Title = null,
    double? Order = null, string? Image = null, string? Name = null, int? PointCount = null, JsonNode? Sections = null,
    JsonNode? Lanes = null, string? Direction = null, bool? Locked = null, JsonNode? Waypoints = null, string? TreeParent = null,
    string? TreeLayout = null, bool? Collapsed = null, string? Icon = null, string? Link = null, string? Layer = null,
    string? Code = null, string? Language = null, JsonNode? Cells = null, JsonNode? Columns = null, bool? Header = null,
    JsonNode? Back = null, bool? Flipped = null);

/// <summary>The shape libraries (spec Q7) and the connector ends an agent can use.</summary>
public sealed record ShapeLibrariesDto(IReadOnlyList<ShapeLibraryDto> Libraries, IReadOnlyList<string> ConnectorEnds)
{
    public static ShapeLibrariesDto Current() => new(
        [.. ShapeCatalog.Shapes.GroupBy(s => s.Library).Select(g => new ShapeLibraryDto(g.Key,
            [.. g.Select(s => new ShapeDto(s.Name, s.W, s.H, s.SectionKeys, s.Fill ?? "white", s.Stroke ?? "gray"))]))],
        BoardConnectors.Arrows);
}

public sealed record ShapeLibraryDto(string Name, IReadOnlyList<ShapeDto> Shapes);

/// <param name="Sections">Its texts besides the main one, by key (<c>sections</c> in add_items).</param>
/// <param name="Fill">Its default fill, and <paramref name="Stroke"/> its default outline.</param>
public sealed record ShapeDto(string Name, double W, double H, IReadOnlyList<string> Sections, string Fill, string Stroke);

/// <summary>An uploaded image: its id goes in an image item's <c>image</c> field.</summary>
public sealed record BoardImageDto(Guid Id, string Name, int Width, int Height)
{
    public static BoardImageDto From(BoardImage i) => new(i.Id, i.Name, i.Width, i.Height);
}

/// <summary>An image's bytes, to serve.</summary>
public sealed record BoardImageContentDto(string FileName, string ContentType, byte[] Content);
