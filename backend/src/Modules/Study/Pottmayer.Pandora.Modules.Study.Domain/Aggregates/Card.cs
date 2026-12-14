using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>One card of a topic (stu003). Its content is shaped by its kind; its schedule lives in stu004.</summary>
public sealed class Card : AggregateRoot<Guid>
{
    public const string Draft = "draft";
    public const string Active = "active";
    public const string Suspended = "suspended";
    public const string Archived = "archived";
    public static readonly IReadOnlyList<string> Statuses = [Active, Suspended, Archived];

    public Guid UserId { get; private set; }
    public Guid TopicId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    /// <summary>Null means the kind's default grader.</summary>
    public string? GraderKey { get; private set; }
    public string Content { get; private set; } = "{}";
    public string Origin { get; private set; } = "manual";
    public string Status { get; private set; } = Active;
    public Guid? SourcePageId { get; private set; }
    public long? SourcePageVersion { get; private set; }
    /// <summary>The page blocks a generated card is based on, as a JSON array of block ids.</summary>
    public string? SourceBlockIds { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Card() { }

    public static Result<Card> Create(
        Guid userId, Guid topicId, ICardKind kind, JsonObject content, string? graderKey, Guid? sourcePageId, long? sourcePageVersion, TimeProvider time)
    {
        var valid = kind.Validate(content);
        if (!valid.IsSuccess) return Result<Card>.Failure(valid.Errors);
        return Result<Card>.Success(new Card
        {
            Id = Guid.CreateVersion7(), UserId = userId, TopicId = topicId, Kind = kind.Key, GraderKey = graderKey,
            Content = content.ToJsonString(), SourcePageId = sourcePageId, SourcePageVersion = sourcePageVersion,
            CreatedAt = time.GetUtcNow(), UpdatedAt = time.GetUtcNow(),
        });
    }

    /// <summary>A card the AI proposed from a page: it waits as a draft, without a schedule, until accepted.</summary>
    public static Result<Card> CreateDraft(
        Guid userId, Guid topicId, ICardKind kind, JsonObject content, Guid sourcePageId, long sourcePageVersion,
        IReadOnlyList<string> blockIds, TimeProvider time)
    {
        var created = Create(userId, topicId, kind, content, null, sourcePageId, sourcePageVersion, time);
        if (created.IsFailure) return created;
        var card = created.Value!;
        card.Origin = "ai";
        card.Status = Draft;
        card.SourceBlockIds = blockIds.Count == 0 ? null : new JsonArray([.. blockIds.Select(id => JsonValue.Create(id))]).ToJsonString();
        return created;
    }

    /// <summary>A draft becomes active; the caller gives it a schedule.</summary>
    public Result Accept(TimeProvider time)
    {
        if (Status != Draft) return Result.Failure([StudyErrors.NotADraft]);
        Status = Active;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    /// <summary>The kind stays; the content, grader and source page can change.</summary>
    public Result Update(ICardKind kind, JsonObject content, string? graderKey, Guid? sourcePageId, long? sourcePageVersion, TimeProvider time)
    {
        var valid = kind.Validate(content);
        if (!valid.IsSuccess) return valid;
        Content = content.ToJsonString();
        GraderKey = graderKey;
        // Block ids belong to the page they were taken from.
        if (sourcePageId != SourcePageId) SourceBlockIds = null;
        SourcePageId = sourcePageId;
        SourcePageVersion = sourcePageVersion;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    public Result SetStatus(string status, TimeProvider time)
    {
        if (Status == Draft) return Result.Failure([StudyErrors.DraftStatus]);
        if (!Statuses.Contains(status)) return Result.Failure([StudyErrors.InvalidStatus]);
        Status = status;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    public JsonObject ContentJson() => JsonNode.Parse(Content)!.AsObject();
}
