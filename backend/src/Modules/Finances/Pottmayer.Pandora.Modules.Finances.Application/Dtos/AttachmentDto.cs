using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// An attachment with its library file's name, type and size; no owner id set means it is queued.
/// <see cref="Url"/> is the authenticated path that serves its bytes. <see cref="ReadAs"/> is set only by an
/// upload whose receipt was read by AI on arrival: the inbox suggestion it became (the attachment is now on it).
/// </summary>
public sealed record AttachmentDto(
    Guid Id,
    Guid? TransactionId,
    Guid? PendingTransactionId,
    Guid? CardStatementId,
    string Kind,
    Guid LibraryFileId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string? Note,
    string Url,
    DateTimeOffset CreatedAt,
    PendingTransactionDto? ReadAs = null)
{
    public static AttachmentDto From(Attachment a, LibraryFileInfo? file) =>
        new(a.Id, a.TransactionId, a.PendingTransactionId, a.CardStatementId, a.Kind.Value, a.LibraryFileId,
            file?.Name ?? string.Empty, file?.ContentType ?? "application/octet-stream", file?.SizeBytes ?? 0,
            a.Note, $"/api/v1/finances/attachments/{a.Id}", a.CreatedAt);

    /// <summary>The attachments with their files, read from the library in one call.</summary>
    public static async Task<IReadOnlyList<AttachmentDto>> FromManyAsync(
        ILibrary library, Guid userId, IReadOnlyList<Attachment> attachments, CancellationToken ct)
    {
        var files = (await library.GetManyAsync(userId, [.. attachments.Select(a => a.LibraryFileId).Distinct()], ct))
            .ToDictionary(f => f.Id);
        return [.. attachments.Select(a => From(a, files.GetValueOrDefault(a.LibraryFileId)))];
    }
}

/// <summary>The bytes and headers needed to serve an attachment download.</summary>
public sealed record AttachmentContentDto(string FileName, string ContentType, byte[] Content);
