using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopics;

public sealed class GetTopicsQueryHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : QueryHandlerBase<GetTopicsQuery, IReadOnlyList<TopicDto>>
{
    protected override async Task<Result<IReadOnlyList<TopicDto>>> HandleAsync(GetTopicsQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var day = await StudyDay.ResolveAsync(timeZones, userId, timeProvider, ct);

        return Ok(await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = await ctx.AcquireRepository<ITopicRepository>().ListForUserAsync(userId, token);
            var cards = await ctx.AcquireRepository<ICardRepository>().ListActiveForUserAsync(userId, null, token);
            var schedules = (await ctx.AcquireRepository<ICardScheduleRepository>().ListForCardsAsync([.. cards.Select(c => c.Id)], token))
                .ToLookup(s => s.CardId);

            IReadOnlyList<TopicDto> dtos = [.. topics.Select(t =>
            {
                var own = cards.Where(c => c.TopicId == t.Id).Select(c => schedules[c.Id].FirstOrDefault(s => s.SchedulerKey == t.SchedulerKey)).ToList();
                return TopicDto.From(t, own.Count,
                    due: own.Count(s => s is { Reps: > 0 } && s.DueAt < day.End),
                    @new: own.Count(s => s is null || s.Reps == 0),
                    mastered: own.Count(s => s is { IsMature: true }));
            })];
            return dtos;
        }, cancellationToken: ct));
    }
}
