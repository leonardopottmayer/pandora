using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>
/// A resume file or a pasted text read by AI into drafts (car012): queued when created, read by the import job.
/// </summary>
public sealed class Import : AggregateRoot<Guid>
{
    public const int TextMaxLength = 100_000;
    public const int ErrorMaxLength = 1_000;

    public Guid UserId { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public string Origin { get; private set; } = string.Empty;
    public Guid? LibraryFileId { get; private set; }
    public string? Text { get; private set; }
    public string Status { get; private set; } = ImportStatuses.Queued;
    public string? Error { get; private set; }
    /// <summary>When the job started reading it.</summary>
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Import() { }

    public static Result<Import> FromText(Guid userId, string origin, string? text, TimeProvider time)
    {
        var trimmed = text?.Trim() ?? "";
        if (trimmed.Length is 0 or > TextMaxLength || !ImportOrigins.All.Contains(origin))
            return Result<Import>.Failure([CareerErrors.InvalidImport]);
        return Result<Import>.Success(New(userId, ImportSources.Text, origin, null, trimmed, time));
    }

    public static Result<Import> FromFile(Guid userId, string origin, Guid libraryFileId, TimeProvider time) =>
        ImportOrigins.All.Contains(origin)
            ? Result<Import>.Success(New(userId, ImportSources.File, origin, libraryFileId, null, time))
            : Result<Import>.Failure([CareerErrors.InvalidImport]);

    private static Import New(Guid userId, string source, string origin, Guid? fileId, string? text, TimeProvider time) =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, Source = source, Origin = origin, LibraryFileId = fileId,
            Text = text, CreatedAt = time.GetUtcNow(),
        };

    public void MarkReading(TimeProvider time) => (Status, StartedAt, UpdatedAt) = (ImportStatuses.Reading, time.GetUtcNow(), time.GetUtcNow());

    public void MarkRead(TimeProvider time) => (Status, UpdatedAt) = (ImportStatuses.Read, time.GetUtcNow());

    public void MarkFailed(string error, TimeProvider time) =>
        (Status, Error, UpdatedAt) = (ImportStatuses.Failed, error.Length > ErrorMaxLength ? error[..ErrorMaxLength] : error, time.GetUtcNow());
}
