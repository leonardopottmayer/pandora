using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>The fields of a work item that a create or an edit sets, all at once.</summary>
public sealed record WorkItemFields(
    string Title,
    string? Description,
    string? AcceptanceCriteria,
    short? Priority,
    Guid? AssigneeId,
    decimal? StoryPoints,
    decimal? OriginalWork,
    decimal? RemainingWork,
    decimal? CompletedWork,
    DateOnly? StartDate,
    DateOnly? DueDate,
    DateOnly? TargetDate,
    IReadOnlyList<string> Tags);

/// <summary>
/// A work item (prj012). The handler checks type, state and parent against the project's process; the item
/// checks its own values. <see cref="Version"/> goes up on every change (optimistic concurrency).
/// </summary>
public sealed class WorkItem : AggregateRoot<Guid>
{
    public const int TitleMaxLength = 255;
    public const int TagMaxLength = 40;

    public Guid ProjectId { get; private set; }
    public int Number { get; private set; }
    public Guid ItemTypeId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? AcceptanceCriteria { get; private set; }
    public Guid StateId { get; private set; }

    /// <summary>Why the item got to its state, one of the transition's reasons; null when none was given.</summary>
    public string? Reason { get; private set; }

    public short? Priority { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public Guid? ReporterId { get; private set; }
    public decimal? StoryPoints { get; private set; }
    public decimal? OriginalWork { get; private set; }
    public decimal? RemainingWork { get; private set; }
    public decimal? CompletedWork { get; private set; }
    public DateOnly? StartDate { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateOnly? TargetDate { get; private set; }
    public string[] Tags { get; private set; } = [];

    /// <summary>The item's place in the backlogs and on the boards (<see cref="ValueObjects.Rank"/>).</summary>
    public string Rank { get; private set; } = string.Empty;

    /// <summary>The iteration (sprint) the item is planned in; null is the backlog.</summary>
    public Guid? IterationId { get; private set; }

    /// <summary>The area of the project the item belongs to (prj009).</summary>
    public Guid? AreaId { get; private set; }

    /// <summary>The release the item ships in (prj011).</summary>
    public Guid? ReleaseId { get; private set; }

    /// <summary>The custom field values as a JSON object keyed by field id (prj007), already checked against the fields.</summary>
    public string Custom { get; private set; } = "{}";

    public int Version { get; private set; } = 1;
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset StateChangedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private WorkItem() { }

    public static Result<WorkItem> Create(
        Guid projectId, int number, Guid itemTypeId, Guid? parentId, WorkflowState state, WorkItemFields fields, Guid userId,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        var item = new WorkItem
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, Number = number, ItemTypeId = itemTypeId, ParentId = parentId,
            StateId = state.Id, ReporterId = userId, CreatedBy = userId, StateChangedAt = now, CreatedAt = now,
            ClosedAt = state.Category == StateCategory.Completed ? now : null,
        };
        return item.Apply(fields) is { } error ? Result<WorkItem>.Failure([error]) : Result<WorkItem>.Success(item);
    }

    /// <summary>Sets every field of an edit. Returns an error and changes nothing when a value is invalid.</summary>
    public Error? Edit(Guid itemTypeId, Guid? parentId, WorkflowState state, WorkItemFields fields, TimeProvider timeProvider)
    {
        var snapshot = (Title, Description, AcceptanceCriteria, Priority, AssigneeId, StoryPoints, OriginalWork,
            RemainingWork, CompletedWork, StartDate, DueDate, TargetDate, Tags);
        if (Apply(fields) is { } error)
        {
            (Title, Description, AcceptanceCriteria, Priority, AssigneeId, StoryPoints, OriginalWork, RemainingWork,
                CompletedWork, StartDate, DueDate, TargetDate, Tags) = snapshot;
            return error;
        }

        var now = timeProvider.GetUtcNow();
        if (state.Id != StateId)
        {
            StateId = state.Id;
            StateChangedAt = now;
            ClosedAt = state.Category == StateCategory.Completed ? now : null;
        }
        ItemTypeId = itemTypeId;
        ParentId = parentId;
        UpdatedAt = now;
        return null;
    }

    /// <summary>Sets the reason of the item's state; the handler checks it against the workflow first.</summary>
    public void SetReason(string? reason) => Reason = reason;

    /// <summary>Sets the item's place; ordering is not a field change, so no version and no history.</summary>
    public void SetRank(string rank) => Rank = rank;

    /// <summary>Sets the iteration; the handler checks it belongs to the project and is not closed.</summary>
    public void SetIteration(Guid? iterationId) => IterationId = iterationId;

    /// <summary>Sets the area; the handler checks it belongs to the project.</summary>
    public void SetArea(Guid? areaId) => AreaId = areaId;

    /// <summary>Sets the release; the handler checks it belongs to the project.</summary>
    public void SetRelease(Guid? releaseId) => ReleaseId = releaseId;

    /// <summary>Sets the custom field values; the handler checks them against the type's fields first.</summary>
    public void SetCustom(string custom) => Custom = custom;

    /// <summary>Moves the item to another state of its type, as when its state is removed from the workflow.</summary>
    public void MoveToState(WorkflowState state, TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        StateId = state.Id;
        Reason = null;
        StateChangedAt = now;
        ClosedAt = state.Category == StateCategory.Completed ? now : null;
        UpdatedAt = now;
    }

    /// <summary>Marks a change that is not a field of the item itself (a comment, an attachment).</summary>
    public void Touch(TimeProvider timeProvider) => UpdatedAt = timeProvider.GetUtcNow();

    public void BumpVersion() => Version++;

    /// <summary>The error <see cref="Edit"/> would give for <paramref name="fields"/>, without changing anything.</summary>
    public static Error? Check(WorkItemFields fields)
    {
        var title = fields.Title?.Trim() ?? string.Empty;
        if (title.Length is 0 or > TitleMaxLength) return ItemErrors.InvalidTitle;
        if (fields.Description is { } d && !RichText.IsValid(d)) return ItemErrors.InvalidRichText;
        if (fields.AcceptanceCriteria is { } a && !RichText.IsValid(a)) return ItemErrors.InvalidRichText;
        if (fields.Priority is < 1 or > 4) return ItemErrors.InvalidValue;
        if (new[] { fields.StoryPoints, fields.OriginalWork, fields.RemainingWork, fields.CompletedWork }.Any(v => v is < 0))
            return ItemErrors.InvalidValue;
        return CleanTags(fields.Tags).Any(t => t.Length > TagMaxLength) ? ItemErrors.InvalidValue : null;
    }

    private static string[] CleanTags(IReadOnlyList<string> tags) =>
        tags.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    private Error? Apply(WorkItemFields fields)
    {
        if (Check(fields) is { } error) return error;

        Title = fields.Title.Trim();
        Description = fields.Description;
        AcceptanceCriteria = fields.AcceptanceCriteria;
        Priority = fields.Priority;
        AssigneeId = fields.AssigneeId;
        StoryPoints = fields.StoryPoints;
        OriginalWork = fields.OriginalWork;
        RemainingWork = fields.RemainingWork;
        CompletedWork = fields.CompletedWork;
        StartDate = fields.StartDate;
        DueDate = fields.DueDate;
        TargetDate = fields.TargetDate;
        Tags = CleanTags(fields.Tags);
        return null;
    }
}
