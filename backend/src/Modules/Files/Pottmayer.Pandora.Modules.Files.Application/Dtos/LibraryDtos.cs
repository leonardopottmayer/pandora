using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Files.Application.Dtos;

/// <param name="HasThumbnail">An image the server could read: <c>/thumbnail</c> serves it small.</param>
/// <param name="UsageCount">How many places use it; null when the list did not ask.</param>
public sealed record LibraryFileDto(
    Guid Id,
    Guid? FolderId,
    string Name,
    string? Extension,
    string ContentType,
    string Category,
    long SizeBytes,
    int? Width,
    int? Height,
    bool HasThumbnail,
    IReadOnlyList<Guid> TagIds,
    int? UsageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    public static LibraryFileDto From(LibraryFile f, IReadOnlyList<Guid> tagIds, int? usageCount) => new(
        f.Id, f.FolderId, f.Name, f.Extension, f.ContentType, f.Category.Value, f.SizeBytes, f.Width, f.Height,
        f.Width is not null, tagIds, usageCount, f.CreatedAt, f.UpdatedAt);
}

/// <summary>One file with what the side panel shows: its original name and where it is used.</summary>
public sealed record LibraryFileDetailDto(LibraryFileDto File, string OriginalFileName, IReadOnlyList<LibraryUsage> Usages);

/// <param name="Module">One of <see cref="LibraryModules"/> for a module's folder.</param>
/// <param name="FileCount">Files directly in the folder.</param>
public sealed record LibraryFolderDto(Guid Id, Guid? ParentId, string Name, string? Module, int FileCount)
{
    public static LibraryFolderDto From(LibraryFolder f, int fileCount) => new(f.Id, f.ParentId, f.Name, f.Module, fileCount);
}

/// <summary>The folder tree, flat (build it from <c>ParentId</c>), with the counts of the root and of everything.</summary>
public sealed record LibraryTreeDto(IReadOnlyList<LibraryFolderDto> Folders, int RootFileCount, int TotalFileCount);

public sealed record TagDto(Guid Id, string Name, string? Color)
{
    public static TagDto From(Tag t) => new(t.Id, t.Name, t.Color);
}

public sealed record LibraryContentDto(string FileName, string ContentType, byte[] Content);

/// <summary>A one-time upload link: <see cref="Token"/> goes in <c>POST /files/library/uploads/{token}</c>.</summary>
public sealed record UploadLinkDto(string Token, DateTimeOffset ExpiresAt);
