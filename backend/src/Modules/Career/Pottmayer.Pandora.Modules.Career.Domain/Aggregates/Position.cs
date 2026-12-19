using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>A job title held at a company for a period (car003); a promotion is a new position.</summary>
public sealed class Position : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string EmploymentType { get; private set; } = string.Empty;
    public string? WorkMode { get; private set; }
    public DateOnly StartDate { get; private set; }
    /// <summary>Null while it is the current position.</summary>
    public DateOnly? EndDate { get; private set; }
    public string? Summary { get; private set; }
    public Guid? NotesPageId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Position() { }

    /// <summary>The caller checks that the company is the user's.</summary>
    public static Result<Position> Create(Guid userId, PositionFields fields, TimeProvider time)
    {
        var position = new Position { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = time.GetUtcNow() };
        var applied = position.Apply(fields);
        return applied.IsSuccess ? Result<Position>.Success(position) : Result<Position>.Failure(applied.Errors);
    }

    public Result Update(PositionFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(PositionFields fields)
    {
        var title = fields.Title?.Trim() ?? "";
        var workMode = Text.Optional(fields.WorkMode);
        var summary = Text.Optional(fields.Summary);
        if (title.Length is 0 or > 120 || !EmploymentTypes.All.Contains(fields.EmploymentType)
            || workMode is not null && !WorkModes.All.Contains(workMode)
            || fields.EndDate < fields.StartDate || summary?.Length > 2_000)
            return Result.Failure([CareerErrors.InvalidPosition]);

        (CompanyId, Title, EmploymentType, WorkMode) = (fields.CompanyId, title, fields.EmploymentType, workMode);
        (StartDate, EndDate, Summary, NotesPageId) = (fields.StartDate, fields.EndDate, summary, fields.NotesPageId);
        return Result.Success();
    }
}

public sealed record PositionFields(
    Guid CompanyId, string Title, string EmploymentType, string? WorkMode, DateOnly StartDate, DateOnly? EndDate,
    string? Summary, Guid? NotesPageId);
