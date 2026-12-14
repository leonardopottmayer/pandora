using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>One card of a topic (stu003). Its content is shaped by its kind; its schedule lives in stu004.</summary>
public sealed class Card : AggregateRoot<Guid>
{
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

    /// <summary>The kind stays; the content, grader and source page can change.</summary>
    public Result Update(ICardKind kind, JsonObject content, string? graderKey, Guid? sourcePageId, long? sourcePageVersion, TimeProvider time)
    {
        var valid = kind.Validate(content);
        if (!valid.IsSuccess) return valid;
        Content = content.ToJsonString();
        GraderKey = graderKey;
        SourcePageId = sourcePageId;
        SourcePageVersion = sourcePageVersion;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    public Result SetStatus(string status, TimeProvider time)
    {
        if (!Statuses.Contains(status)) return Result.Failure([StudyErrors.InvalidStatus]);
        Status = status;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    public JsonObject ContentJson() => JsonNode.Parse(Content)!.AsObject();
}
