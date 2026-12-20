using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>An item in a radar (rdr005): its status in the pipeline, its scores in this radar and the user's marks.</summary>
public sealed class RadarItem : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public Guid RadarId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid? SourceId { get; private set; }
    public Guid? TopicId { get; private set; }
    public Guid? StoryId { get; private set; }
    public string Status { get; private set; } = RadarItemStatus.New;
    public string? FilterReason { get; private set; }
    public int? Relevance { get; private set; }
    public int? Quality { get; private set; }
    public string? Summary { get; private set; }
    public string? Reason { get; private set; }
    public string? QualityReason { get; private set; }
    public string[] Tags { get; private set; } = [];

    /// <summary>A must-have word matched: the item goes to the digest whatever its score (§4.1).</summary>
    public bool MustHave { get; private set; }

    public bool Discovery { get; private set; }
    public string? Feedback { get; private set; }
    public bool Saved { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public DateTimeOffset? NotifiedAt { get; private set; }
    public DateTimeOffset? DigestedAt { get; private set; }
    public int Attempts { get; private set; }

    /// <summary>When the relevance step ran; counts against the user's daily limit (§4.5).</summary>
    public DateTimeOffset? ScoredAt { get; private set; }

    /// <summary>When the quality step ran.</summary>
    public DateTimeOffset? QualityAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private RadarItem() { }

    /// <param name="filterReason">Why the cheap filter stopped it, or null when it goes on to the scores.</param>
    public static RadarItem Create(
        Guid userId, Guid radarId, Guid itemId, Guid? sourceId, Guid? topicId, string? filterReason, bool mustHave, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, RadarId = radarId, ItemId = itemId, SourceId = sourceId, TopicId = topicId,
            Status = filterReason is null ? RadarItemStatus.New : RadarItemStatus.Filtered, FilterReason = filterReason, MustHave = mustHave,
            CreatedAt = timeProvider.GetUtcNow(),
        };

    /// <summary>Feedback (<c>up</c>, <c>down</c>, or null to clear), saved and read; each null argument leaves its mark as is.</summary>
    public Result<RadarItem> Mark(string? feedback, bool clearFeedback, bool? saved, bool? read, TimeProvider timeProvider)
    {
        if (feedback is not null && !ItemFeedback.IsSupported(feedback)) return Result<RadarItem>.Failure([RadarErrors.InvalidFeedback]);
        var now = timeProvider.GetUtcNow();
        if (feedback is not null || clearFeedback) Feedback = feedback;
        if (saved is { } s) Saved = s;
        if (read is { } r) ReadAt = r ? ReadAt ?? now : null;
        UpdatedAt = now;
        return Result<RadarItem>.Success(this);
    }

    public void JoinStory(Guid storyId, DateTimeOffset now) => (StoryId, UpdatedAt) = (storyId, now);

    public void MarkNotified(DateTimeOffset now) => (NotifiedAt, UpdatedAt) = (now, now);

    public void MarkDigested(DateTimeOffset now) => (DigestedAt, UpdatedAt) = (now, now);

    /// <summary>Sent in a digest's discovery share (R5): just under the radar's relevance bar.</summary>
    public void MarkDiscovery(DateTimeOffset now) => (Discovery, DigestedAt, UpdatedAt) = (true, now, now);

    /// <summary>Failed AI calls on one step before the item leaves its queue.</summary>
    public const int MaxAttempts = 2;

    /// <summary>The relevance step's answer (§4.2); the quality step starts with a clean count of attempts.</summary>
    public void ApplyRelevance(int relevance, string? summary, string? reason, IReadOnlyList<string> tags, DateTimeOffset now)
    {
        Status = RadarItemStatus.Scored;
        (Relevance, Summary, Reason, Tags) = (Math.Clamp(relevance, 0, 100), summary, reason, [.. tags]);
        (Attempts, ScoredAt, UpdatedAt) = (0, now, now);
    }

    /// <summary>The quality step's answer (§4.3).</summary>
    public void ApplyQuality(int quality, string? reason, DateTimeOffset now)
    {
        (Quality, QualityReason) = (Math.Clamp(quality, 0, 100), reason);
        (Attempts, QualityAt, UpdatedAt) = (0, now, now);
    }

    /// <summary>A failed AI call: retried in the next run, then given up. A new item gives up as <c>failed</c> and shows unscored.</summary>
    public void FailAttempt(DateTimeOffset now)
    {
        Attempts++;
        if (Attempts >= MaxAttempts && Status == RadarItemStatus.New) Status = RadarItemStatus.Failed;
        UpdatedAt = now;
    }
}
