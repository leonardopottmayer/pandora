using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Application.Services;

/// <summary>Replays cards' logs through a method and stores the result: switching methods and undo (spec §4.1, §8.4).</summary>
internal static class ScheduleRebuilder
{
    public static async Task RebuildAsync(
        ICardScheduleRepository schedules, IReviewRepository reviews, IReviewScheduler scheduler, Topic topic,
        IReadOnlyList<Card> cards, CancellationToken ct)
    {
        if (cards.Count == 0) return;
        var ids = cards.Select(c => c.Id).ToList();
        // Filtered again in memory: an undo in this same unit of work is not saved yet.
        var log = (await reviews.ListLiveForCardsAsync(ids, ct)).Where(r => r.UndoneAt is null).ToLookup(r => r.CardId);
        var existing = (await schedules.ListForCardsAsync(ids, ct)).Where(s => s.SchedulerKey == scheduler.Key).ToDictionary(s => s.CardId);
        var parameters = StudyCatalog.Parameters(topic);

        foreach (var card in cards)
        {
            var progress = ScheduleProgress.Replay(scheduler, parameters, card.CreatedAt, log[card.Id].Select(r => (r.ParsedRating, r.ReviewedAt)));
            if (existing.TryGetValue(card.Id, out var schedule))
            {
                schedule.Set(progress);
                await schedules.UpdateAsync(schedule, ct);
            }
            else await schedules.AddAsync(CardSchedule.Create(card.Id, card.UserId, scheduler.Key, progress), ct);
        }
    }
}
