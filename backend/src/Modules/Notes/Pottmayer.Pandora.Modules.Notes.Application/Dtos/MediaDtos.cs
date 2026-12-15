using Pottmayer.Pandora.Modules.Files.Abstractions.Library;

namespace Pottmayer.Pandora.Modules.Notes.Application.Dtos;

/// <summary>
/// A library file as a page shows it. <see cref="Url"/> is the authenticated path a note embeds
/// (<c>![](/api/v1/notes/media/{id})</c>); <see cref="ThumbnailUrl"/> is set for an image. An
/// <c>image</c> is a picture the server could read; anything else is a <c>file</c>.
/// </summary>
public sealed record MediaItemDto(
    Guid Id,
    string Kind,
    string Name,
    string ContentType,
    long SizeBytes,
    int? Width,
    int? Height,
    string Url,
    string? ThumbnailUrl)
{
    public const string BasePath = "/api/v1/notes/media";

    public static MediaItemDto From(LibraryFileInfo f)
    {
        var image = f.Width is not null;
        return new(f.Id, image ? "image" : "file", f.Name, f.ContentType, f.SizeBytes, f.Width, f.Height,
            $"{BasePath}/{f.Id}", image ? $"{BasePath}/{f.Id}/thumbnail" : null);
    }
}

/// <summary>The bytes and headers needed to serve a file, or its thumbnail.</summary>
public sealed record MediaContentDto(string FileName, string ContentType, byte[] Content)
{
    public static MediaContentDto From(LibraryContent c) => new(c.FileName, c.ContentType, c.Content);
}
