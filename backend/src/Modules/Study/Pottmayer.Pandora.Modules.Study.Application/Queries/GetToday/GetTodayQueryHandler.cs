using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetToday;

public sealed class GetTodayQueryHandler(
    IUnitOfWorkFactory factory, StudyCatalog catalog, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : QueryHandlerBase<GetTodayQuery, TodayDto>
{
    /// <summary>How far back the streak looks.</summary>
    private const int StreakWindowDays = 400;

    protected override async Task<Result<TodayDto>> HandleAsync(GetTodayQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var day = await StudyDay.ResolveAsync(timeZones, input.UserId, timeProvider, ct);

        return Ok(await LoadAsync(factory, catalog, day, input.UserId, input.TopicId, ct));
    }

    /// <summary>The session of a user's day; the daily reminder counts it too.</summary>
    public static async Task<TodayDto> LoadAsync(IUnitOfWorkFactory factory, StudyCatalog catalog, StudyDay day, Guid userId, Guid? topicId, CancellationToken ct)
    {
        var data = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = (await ctx.AcquireRepository<ITopicRepository>().ListForUserAsync(userId, token))
                .Where(t => t.ArchivedAt is null && (topicId is null || t.Id == topicId)).ToList();
            var cards = await ctx.AcquireRepository<ICardRepository>().ListActiveForUserAsync(userId, topicId, token);
            var schedules = await ctx.AcquireRepository<ICardScheduleRepository>().ListForCardsAsync([.. cards.Select(c => c.Id)], token);
            var reviews = await ctx.AcquireRepository<IReviewRepository>()
                .ListLiveForUserSinceAsync(userId, day.Start.AddDays(-StreakWindowDays), token);
            return (topics, cards, schedules, reviews);
        }, cancellationToken: ct);

        return Build(catalog, day, data.topics, data.cards, data.schedules, data.reviews);
    }

    /// <summary>The session from what is loaded; pure, so it is tested without a database.</summary>
    public static TodayDto Build(StudyCatalog catalog, StudyDay day, IReadOnlyList<Topic> topics, IReadOnlyList<Card> cards, IReadOnlyList<CardSchedule> schedules, IReadOnlyList<Review> reviews)
    {
        var topicById = topics.ToDictionary(t => t.Id);
        var scheduleOf = schedules.ToLookup(s => s.CardId);
        var today = reviews.Where(r => r.ReviewedAt >= day.Start).ToList();
        var reviewedToday = today.GroupBy(r => r.CardId).ToDictionary(g => g.Key, g => g.Count());

        var candidates = new List<Candidate>();
        foreach (var card in cards)
        {
            if (!topicById.TryGetValue(card.TopicId, out var topic) || catalog.Kind(card.Kind) is null) continue;
            var schedule = scheduleOf[card.Id].FirstOrDefault(s => s.SchedulerKey == topic.SchedulerKey);
            var reps = schedule?.Reps ?? 0;
            var dueAt = schedule?.DueAt ?? card.CreatedAt;
            if (reps > 0 && dueAt >= day.End) continue;
            reviewedToday.TryGetValue(card.Id, out var answersToday);
            candidates.Add(new Candidate(card, topic, dueAt, reps == 0,
                // A card answered today and due again today is still being learned: no limit holds it back.
                Learning: reps > 0 && answersToday > 0,
                Overdue: reps > 0 && schedule!.LastReviewedAt is { } last && dueAt > last
                    ? (day.Now - dueAt).TotalSeconds / (dueAt - last).TotalSeconds
                    : 0));
        }

        var picked = new List<Candidate>();
        var moreDue = 0;
        var moreNew = 0;
        var perTopic = new List<TodayTopicDto>();
        foreach (var group in candidates.GroupBy(c => c.Topic.Id))
        {
            var topic = group.First().Topic;
            // Cards of the topic answered today: new today when every answer they have is from today.
            var answered = cards.Where(c => c.TopicId == topic.Id && reviewedToday.ContainsKey(c.Id)).ToList();
            var introduced = answered.Count(c => scheduleOf[c.Id].Any(s => s.SchedulerKey == topic.SchedulerKey && s.Reps == reviewedToday[c.Id]));
            var reviewed = answered.Count - introduced;

            var learning = group.Where(c => c.Learning).ToList();
            var due = group.Where(c => !c.IsNew && !c.Learning).OrderByDescending(c => c.Overdue).ToList();
            var fresh = group.Where(c => c.IsNew).OrderBy(c => c.Card.CreatedAt).ToList();
            var dueTaken = due.Take(Math.Max(0, topic.ReviewsPerDay - reviewed)).ToList();
            var newTaken = fresh.Take(Math.Max(0, topic.NewCardsPerDay - introduced)).ToList();

            picked.AddRange(learning);
            picked.AddRange(dueTaken);
            picked.AddRange(newTaken);
            moreDue += due.Count - dueTaken.Count;
            moreNew += fresh.Count - newTaken.Count;
            perTopic.Add(new TodayTopicDto(topic.Id, topic.Name, topic.Icon, topic.Color, learning.Count + dueTaken.Count, newTaken.Count));
        }

        // Seen cards by how overdue they are (relative to their interval), then new ones; topics take turns in each group.
        var ordered = Interleave(picked.Where(c => !c.IsNew).OrderBy(c => c.DueAt > day.Now).ThenByDescending(c => c.Overdue).ThenBy(c => c.DueAt))
            .Concat(Interleave(picked.Where(c => c.IsNew)));

        var cardsDto = ordered.Select(c => new TodayCardDto(c.Card.Id, c.Topic.Id, c.Card.Kind, catalog.GraderFor(c.Card).Key,
            catalog.Kind(c.Card.Kind)!.ForReview(c.Card.ContentJson()), c.IsNew, c.DueAt)).ToList();

        return new TodayDto(cardsDto, [.. perTopic.OrderBy(t => t.Name)], moreDue, moreNew, today.Count, Streak(day, reviews));
    }

    /// <summary>Round-robin across topics, keeping each topic's own order.</summary>
    private static IEnumerable<Candidate> Interleave(IEnumerable<Candidate> ordered)
    {
        var queues = ordered.GroupBy(c => c.Topic.Id).Select(g => new Queue<Candidate>(g)).ToList();
        while (queues.Count > 0)
        {
            foreach (var queue in queues) yield return queue.Dequeue();
            queues.RemoveAll(q => q.Count == 0);
        }
    }

    private static int Streak(StudyDay day, IReadOnlyList<Review> reviews)
    {
        var days = reviews.Select(r => day.DateOf(r.ReviewedAt)).ToHashSet();
        var cursor = day.DateOf(day.Now);
        if (!days.Contains(cursor)) cursor = cursor.AddDays(-1);
        var streak = 0;
        while (days.Contains(cursor)) { streak++; cursor = cursor.AddDays(-1); }
        return streak;
    }

    private sealed record Candidate(Card Card, Topic Topic, DateTimeOffset DueAt, bool IsNew, bool Learning, double Overdue);
}
