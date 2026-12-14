using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Study.Presentation.Requests;

public sealed record CreateTopicRequest(
    string Name, string? Description, string? Icon, string? Color, int? NewCardsPerDay, int? ReviewsPerDay, string? SchedulerKey,
    Guid? ParentId = null);

public sealed record UpdateTopicRequest(
    string Name, string? Description, string? Icon, string? Color, int NewCardsPerDay, int ReviewsPerDay, string SchedulerKey,
    Guid? ParentId = null);

public sealed record SuggestTopicsRequest(Guid? ParentId);

public sealed record WriteStarterPageRequest(Guid? FolderId);

public sealed record AddTopicSourceRequest(string Kind, Guid NotesId, bool IncludeChildren);

public sealed record CreateCardRequest(string Kind, JsonObject Content, string? GraderKey, Guid? SourcePageId);

public sealed record UpdateCardRequest(JsonObject Content, string? GraderKey, Guid? SourcePageId);

public sealed record SetCardStatusRequest(string Status);

public sealed record CheckAnswerRequest(string? Answer);

public sealed record AnswerCardRequest(string Rating, string? Answer, string? SuggestedRating, string? Feedback, int? DurationMs);

public sealed record GenerateCardsRequest(Guid PageId, IReadOnlyList<string> Kinds, int PerPage);

public sealed record CardIdsRequest(IReadOnlyList<Guid> CardIds);

public sealed record PageIdsRequest(IReadOnlyList<Guid> PageIds);

public sealed record UpdateSettingsRequest(bool ReminderEnabled, string ReminderTime, int DefaultNewCardsPerDay, int DefaultReviewsPerDay);
