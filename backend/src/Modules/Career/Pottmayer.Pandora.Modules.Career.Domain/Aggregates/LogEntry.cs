using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>A short note of the day (car008). Typed by the user, it is final: no draft (spec §6).</summary>
public sealed class LogEntry : AggregateRoot<Guid>
{
    public const int TextMaxLength = 4_000;

    public Guid UserId { get; private set; }
    public DateOnly OccurredOn { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public string Text { get; private set; } = string.Empty;
    public Guid? PositionId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private LogEntry() { }

    /// <summary>The caller checks that the position and project are the user's.</summary>
    public static Result<LogEntry> Create(Guid userId, LogEntryFields fields, TimeProvider time)
    {
        var entry = new LogEntry { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = entry.Apply(fields);
        return applied.IsSuccess ? Result<LogEntry>.Success(entry) : Result<LogEntry>.Failure(applied.Errors);
    }

    public Result Update(LogEntryFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(LogEntryFields fields)
    {
        var text = fields.Text?.Trim() ?? "";
        if (text.Length is 0 or > TextMaxLength || !LogEntryKinds.All.Contains(fields.Kind))
            return Result.Failure([CareerErrors.InvalidLogEntry]);
        (OccurredOn, Kind, Text, PositionId, ProjectId) = (fields.OccurredOn, fields.Kind, text, fields.PositionId, fields.ProjectId);
        return Result.Success();
    }
}

public sealed record LogEntryFields(DateOnly OccurredOn, string Kind, string Text, Guid? PositionId, Guid? ProjectId);
