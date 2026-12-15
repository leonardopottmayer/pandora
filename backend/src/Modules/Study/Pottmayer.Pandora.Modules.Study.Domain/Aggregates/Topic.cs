using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>What the user studies (stu001): its cards, its Notes sources and the review method they follow.</summary>
public sealed class Topic : AggregateRoot<Guid>
{
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 500;
    public const int DefaultNewCardsPerDay = 10;
    public const int DefaultReviewsPerDay = 100;

    public Guid UserId { get; private set; }
    /// <summary>The topic this one belongs to in the user's tree; null at the top.</summary>
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? Icon { get; private set; }
    public string? Color { get; private set; }
    public string SchedulerKey { get; private set; } = string.Empty;
    /// <summary>The method's parameters as JSON.</summary>
    public string SchedulerParams { get; private set; } = "{}";
    public int NewCardsPerDay { get; private set; }
    public int ReviewsPerDay { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Topic() { }

    public static Result<Topic> Create(Guid userId, TopicSettings settings, string schedulerKey, string schedulerParams, TimeProvider time)
    {
        var topic = new Topic
        {
            Id = Guid.CreateVersion7(), UserId = userId, SchedulerKey = schedulerKey, SchedulerParams = schedulerParams,
            CreatedAt = time.GetUtcNow(), UpdatedAt = time.GetUtcNow(),
        };
        var applied = topic.Update(settings, time);
        return applied.IsSuccess ? Result<Topic>.Success(topic) : Result<Topic>.Failure(applied.Errors);
    }

    public Result Update(TopicSettings settings, TimeProvider time)
    {
        var name = settings.Name?.Trim() ?? "";
        var description = string.IsNullOrWhiteSpace(settings.Description) ? null : settings.Description.Trim();
        if (name.Length is 0 or > NameMaxLength || description?.Length > DescriptionMaxLength
            || settings.Icon?.Length > 50 || settings.Color?.Length > 20
            || settings.NewCardsPerDay is < 0 or > 1_000 || settings.ReviewsPerDay is < 0 or > 10_000)
            return Result.Failure([StudyErrors.InvalidTopic]);

        Name = name;
        Description = description;
        Icon = string.IsNullOrWhiteSpace(settings.Icon) ? null : settings.Icon;
        Color = string.IsNullOrWhiteSpace(settings.Color) ? null : settings.Color;
        NewCardsPerDay = settings.NewCardsPerDay;
        ReviewsPerDay = settings.ReviewsPerDay;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    /// <summary>The caller replays every card's log through the new method.</summary>
    public void SwitchScheduler(string schedulerKey, string schedulerParams, TimeProvider time)
    {
        SchedulerKey = schedulerKey;
        SchedulerParams = schedulerParams;
        UpdatedAt = time.GetUtcNow();
    }

    /// <summary>The caller checks the parent with <see cref="CanMoveUnder"/>.</summary>
    public void MoveTo(Guid? parentId, TimeProvider time)
    {
        ParentId = parentId;
        UpdatedAt = time.GetUtcNow();
    }

    /// <summary>
    /// Whether a topic (null: one not created yet) can sit under <paramref name="parentId"/>: the parent is one of
    /// the user's <paramref name="topics"/>, and neither the topic itself nor one of its descendants.
    /// </summary>
    public static bool CanMoveUnder(IReadOnlyCollection<Topic> topics, Guid? topicId, Guid? parentId)
    {
        if (parentId is null) return true;
        var parentOf = topics.ToDictionary(t => t.Id, t => t.ParentId);
        if (!parentOf.ContainsKey(parentId.Value)) return false;
        // Walk up from the parent: meeting the topic means the parent is the topic or below it.
        for (Guid? cursor = parentId; cursor is { } id; cursor = parentOf.GetValueOrDefault(id))
            if (id == topicId) return false;
        return true;
    }

    public void SetArchived(bool archived, TimeProvider time)
    {
        ArchivedAt = archived ? ArchivedAt ?? time.GetUtcNow() : null;
        UpdatedAt = time.GetUtcNow();
    }
}

public sealed record TopicSettings(string Name, string? Description, string? Icon, string? Color, int NewCardsPerDay, int ReviewsPerDay);
