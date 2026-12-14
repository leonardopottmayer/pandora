using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Application.Dtos;

/// <param name="Due">Cards already seen that are due by the end of the user's day.</param>
/// <param name="New">Cards never reviewed.</param>
/// <param name="Mastered">Cards whose interval reached <see cref="CardSchedule.MatureInterval"/>.</param>
/// <param name="ParentId">The parent topic in the tree; null at the top.</param>
public sealed record TopicDto(
    Guid Id, string Name, string? Description, string? Icon, string? Color, string SchedulerKey, int NewCardsPerDay,
    int ReviewsPerDay, DateTimeOffset? ArchivedAt, DateTimeOffset CreatedAt, int Cards = 0, int Due = 0, int New = 0,
    int Mastered = 0, Guid? ParentId = null)
{
    public static TopicDto From(Topic t, int cards = 0, int due = 0, int @new = 0, int mastered = 0) =>
        new(t.Id, t.Name, t.Description, t.Icon, t.Color, t.SchedulerKey, t.NewCardsPerDay, t.ReviewsPerDay, t.ArchivedAt, t.CreatedAt,
            cards, due, @new, mastered, t.ParentId);
}

/// <param name="Kind">folder or page.</param>
/// <param name="Available">False when the folder or page is gone or the user can no longer read Notes.</param>
/// <summary>A topic the AI proposes to study next; nothing is created until the user accepts it.</summary>
/// <param name="Reason">Why this topic, in one sentence.</param>
public sealed record TopicSuggestionDto(string Name, string? Description, string Reason);

public sealed record TopicSourceDto(
    Guid Id, string Kind, Guid NotesId, bool IncludeChildren, bool Available, string? Name, IReadOnlyList<SourcePageDto> Pages);

/// <param name="VersionSeen">The version cards were last generated from or that was marked as seen; null when never.</param>
/// <param name="Changed">The page changed since then.</param>
public sealed record SourcePageDto(Guid PageId, string Title, long Version, long? VersionSeen, bool Changed);

/// <param name="Grader">The grader in effect: the card's own or its kind's default.</param>
public sealed record CardDto(
    Guid Id, Guid TopicId, string Kind, string? GraderKey, string Grader, JsonObject Content, string Status, Guid? SourcePageId,
    DateTimeOffset? DueAt, int Reps, int Lapses, DateTimeOffset? LastReviewedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static CardDto From(Card c, string grader, CardSchedule? s) =>
        new(c.Id, c.TopicId, c.Kind, c.GraderKey, grader, c.ContentJson(), c.Status, c.SourcePageId,
            s?.DueAt, s?.Reps ?? 0, s?.Lapses ?? 0, s?.LastReviewedAt, c.CreatedAt, c.UpdatedAt);
}

/// <param name="Cards">The session, in order.</param>
/// <param name="MoreDue">Due cards left out by the daily review limits.</param>
/// <param name="MoreNew">New cards left out by the daily new-card limits.</param>
/// <param name="Streak">Days in a row with at least one review, counting today or yesterday.</param>
public sealed record TodayDto(
    IReadOnlyList<TodayCardDto> Cards, IReadOnlyList<TodayTopicDto> Topics, int MoreDue, int MoreNew, int ReviewedToday, int Streak);

/// <param name="Prompt">What the card shows before the answer; never the answer.</param>
public sealed record TodayCardDto(Guid CardId, Guid TopicId, string Kind, string Grader, JsonObject Prompt, bool IsNew, DateTimeOffset DueAt);

public sealed record TodayTopicDto(Guid TopicId, string Name, string? Icon, string? Color, int Due, int New);

/// <param name="SuggestedRating">again, hard, good or easy; null when the user rates on their own.</param>
/// <param name="Content">The whole card, answer included, to show after answering.</param>
/// <param name="GraderFailed">The grader could not answer (the Assistant is off or failed): the user rates on their own.</param>
/// <param name="SourcePageId">The card's Notes page, for the source excerpt (GET cards/{id}/source).</param>
public sealed record CheckAnswerDto(string Grader, string? SuggestedRating, string? Feedback, JsonObject Content, bool GraderFailed, Guid? SourcePageId);

public sealed record AnswerDto(Guid ReviewId, DateTimeOffset DueAt, int Reps, int Lapses);

public sealed record CatalogDto(IReadOnlyList<string> Schedulers, IReadOnlyList<CatalogKindDto> Kinds, IReadOnlyList<string> Graders);

public sealed record CatalogKindDto(string Key, string DefaultGrader);

/// <param name="Drafts">The new drafts, waiting to be accepted.</param>
/// <param name="Invalid">Cards the assistant wrote that did not fit their kind and were dropped.</param>
/// <param name="Repeated">Cards dropped because the topic already asks the same question.</param>
/// <param name="Parts">How many pieces the page was read in (pages over 32,000 characters are split at headings).</param>
public sealed record GenerateCardsDto(IReadOnlyList<CardDto> Drafts, int Invalid, int Repeated, int Parts);

/// <param name="Blocks">The text of the blocks the card comes from; empty for a card that names none.</param>
public sealed record CardSourceDto(Guid PageId, string Title, IReadOnlyList<string> Blocks);

/// <param name="ReminderTime">Local time, "HH:mm".</param>
public sealed record StudySettingsDto(bool ReminderEnabled, string ReminderTime, int DefaultNewCardsPerDay, int DefaultReviewsPerDay)
{
    public static StudySettingsDto From(StudySettings s) =>
        new(s.ReminderEnabled, s.ReminderTime.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture), s.DefaultNewCardsPerDay, s.DefaultReviewsPerDay);
}
