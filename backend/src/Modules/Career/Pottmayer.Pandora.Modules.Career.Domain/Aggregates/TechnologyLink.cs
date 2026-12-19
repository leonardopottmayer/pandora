namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>Where a technology was used (car007): exactly one position, project, log entry or achievement.</summary>
public sealed class TechnologyLink
{
    public Guid Id { get; private set; }
    public Guid TechnologyId { get; private set; }
    public Guid? PositionId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid? LogEntryId { get; private set; }
    public Guid? AchievementId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Guid OwnerId => PositionId ?? ProjectId ?? LogEntryId ?? AchievementId!.Value;

    private TechnologyLink() { }

    public static TechnologyLink Create(Guid technologyId, TechnologyOwner owner, TimeProvider time) => new()
    {
        Id = Guid.CreateVersion7(), TechnologyId = technologyId, CreatedAt = time.GetUtcNow(),
        PositionId = owner.Kind == TechnologyOwnerKind.Position ? owner.Id : null,
        ProjectId = owner.Kind == TechnologyOwnerKind.Project ? owner.Id : null,
        LogEntryId = owner.Kind == TechnologyOwnerKind.LogEntry ? owner.Id : null,
        AchievementId = owner.Kind == TechnologyOwnerKind.Achievement ? owner.Id : null,
    };
}

public enum TechnologyOwnerKind { Position, Project, LogEntry, Achievement }

/// <summary>The row a set of technologies is attached to.</summary>
public sealed record TechnologyOwner(TechnologyOwnerKind Kind, Guid Id);
