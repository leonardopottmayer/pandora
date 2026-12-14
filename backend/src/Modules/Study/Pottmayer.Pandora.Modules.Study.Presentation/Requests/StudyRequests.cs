using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Study.Presentation.Requests;

public sealed record CreateTopicRequest(
    string Name, string? Description, string? Icon, string? Color, int? NewCardsPerDay, int? ReviewsPerDay, string? SchedulerKey);

public sealed record UpdateTopicRequest(
    string Name, string? Description, string? Icon, string? Color, int NewCardsPerDay, int ReviewsPerDay, string SchedulerKey);

public sealed record AddTopicSourceRequest(string Kind, Guid NotesId, bool IncludeChildren);

public sealed record CreateCardRequest(string Kind, JsonObject Content, string? GraderKey, Guid? SourcePageId);

public sealed record UpdateCardRequest(JsonObject Content, string? GraderKey, Guid? SourcePageId);

public sealed record SetCardStatusRequest(string Status);

public sealed record CheckAnswerRequest(string? Answer);

public sealed record AnswerCardRequest(string Rating, string? Answer, string? SuggestedRating, string? Feedback, int? DurationMs);
