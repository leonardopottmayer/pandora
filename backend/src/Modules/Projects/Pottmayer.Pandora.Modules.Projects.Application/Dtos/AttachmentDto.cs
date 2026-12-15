using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

public sealed record AttachmentDto(
    Guid Id, Guid ItemId, Guid LibraryFileId, string FileName, string ContentType, long SizeBytes, Guid UploadedBy, DateTimeOffset CreatedAt)
{
    public static AttachmentDto From(ItemAttachment a, LibraryFileInfo? file) =>
        new(a.Id, a.ItemId, a.LibraryFileId, file?.Name ?? string.Empty, file?.ContentType ?? "application/octet-stream",
            file?.SizeBytes ?? 0, a.UploadedBy, a.CreatedAt);

    /// <summary>The attachments with their files, read from each uploader's library.</summary>
    public static async Task<IReadOnlyList<AttachmentDto>> FromManyAsync(
        ILibrary library, IReadOnlyList<ItemAttachment> attachments, CancellationToken ct)
    {
        var files = new Dictionary<Guid, LibraryFileInfo>();
        foreach (var byUploader in attachments.GroupBy(a => a.UploadedBy))
            foreach (var file in await library.GetManyAsync(byUploader.Key, [.. byUploader.Select(a => a.LibraryFileId).Distinct()], ct))
                files[file.Id] = file;
        return [.. attachments.Select(a => From(a, files.GetValueOrDefault(a.LibraryFileId)))];
    }
}
