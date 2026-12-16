using System.Text.Json;
using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;

/// <summary>A board in the list, without its document; <paramref name="HasPicture"/> when the web took one (its thumbnail).</summary>
/// <param name="FolderId">The folder it sits in; null at the root.</param>
public sealed record BoardSummaryDto(
    Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, bool HasPicture = false, Guid? FolderId = null)
{
    public static BoardSummaryDto From(Board b, bool hasPicture = false) =>
        new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt, hasPicture, b.FolderId);
}

/// <summary>A folder of boards; <paramref name="ParentId"/> is null at the root.</summary>
public sealed record FolderDto(Guid Id, Guid? ParentId, string Name, DateTimeOffset CreatedAt)
{
    public static FolderDto From(Folder f) => new(f.Id, f.ParentId, f.Name, f.CreatedAt);
}

/// <summary>A board with its document and the <paramref name="Version"/> the next save must name.</summary>
public sealed record BoardDto(
    Guid Id, string Name, bool Archived, int ItemCount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, int Version,
    JsonElement Document, Guid? FolderId = null)
{
    public static BoardDto From(Board b, BoardContent c)
    {
        using var document = JsonDocument.Parse(c.Document);
        return new(b.Id, b.Name, b.ArchivedAt is not null, b.ItemCount, b.CreatedAt, b.UpdatedAt, c.Version,
            document.RootElement.Clone(), b.FolderId);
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
    /// <summary>The image with its library file's name and upright size.</summary>
    public static BoardImageDto From(BoardImage i, LibraryFileInfo file) => new(i.Id, file.Name, file.Width ?? 0, file.Height ?? 0);
}

/// <summary>An image's bytes, to serve.</summary>
public sealed record BoardImageContentDto(string FileName, string ContentType, byte[] Content);

/// <summary>A pack the user may add items from; <see cref="IsOwn"/> marks one they made.</summary>
public sealed record PackDto(Guid Id, string Key, string Name, string? Description, string Access, int Revision, bool IsOwn)
{
    public static PackDto From(Pack p) => new(p.Id, p.Key, p.Name, p.Description, p.Access.Value, p.Revision, !p.IsSystem);
}

/// <summary>A template from a pack: <see cref="Template"/> (<c>pack.key</c>) creates a board from it.</summary>
/// <param name="Category">The gallery category (flows, software, cloud, agile, workshops, research, strategy, presentations); null when it has none.</param>
public sealed record PackTemplateDto(string Template, string PackName, string Name, int ItemCount, JsonElement Document, string? Category)
{
    public static PackTemplateDto From(Pack pack, PackItemSummary item)
    {
        using var document = JsonDocument.Parse(item.Data);
        var root = document.RootElement.Clone();
        var count = root.TryGetProperty("items", out var items) ? items.GetArrayLength() : 0;
        return new($"{pack.Key}.{item.Key}", pack.Name, item.Name, count, root, item.Category);
    }
}

/// <summary>A pack item; <see cref="Data"/> is its catalog JSON (a shape's size and sections, a logo's color).</summary>
public sealed record PackItemDto(string Kind, string Key, string Name, string[] Tags, JsonElement Data)
{
    public static PackItemDto From(PackItemSummary i)
    {
        using var data = JsonDocument.Parse(i.Data);
        return new(i.Kind.Value, i.Key, i.Name, i.Tags, data.RootElement.Clone());
    }
}

/// <summary>The items an agent's edit added, changed or removed, and the board's new version.</summary>
public sealed record BoardItemsEditedDto(string[] Ids, int Version);
