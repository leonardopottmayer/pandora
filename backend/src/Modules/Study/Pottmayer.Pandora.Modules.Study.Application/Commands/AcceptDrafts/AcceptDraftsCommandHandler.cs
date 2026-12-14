using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.AcceptDrafts;

public sealed class AcceptDraftsCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, TimeProvider timeProvider)
    : CommandHandlerBase<AcceptDraftsCommand, IReadOnlyList<CardDto>>
{
    protected override async Task<Result<IReadOnlyList<CardDto>>> HandleAsync(AcceptDraftsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topic = await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return Result<IReadOnlyList<CardDto>>.Failure([StudyErrors.TopicNotFound]);
            var scheduler = catalog.Scheduler(topic.SchedulerKey);
            if (scheduler is null) return Result<IReadOnlyList<CardDto>>.Failure([StudyErrors.UnknownScheduler]);

            var cards = ctx.AcquireRepository<ICardRepository>();
            var schedules = ctx.AcquireRepository<ICardScheduleRepository>();
            var byId = (await cards.ListForTopicAsync(topic.Id, token)).ToDictionary(c => c.Id);
            var accepted = new List<CardDto>();
            foreach (var id in input.CardIds.Distinct())
            {
                if (!byId.TryGetValue(id, out var card)) return Result<IReadOnlyList<CardDto>>.Failure([StudyErrors.CardNotFound]);
                var accept = card.Accept(timeProvider);
                if (accept.IsFailure) return Result<IReadOnlyList<CardDto>>.Failure(accept.Errors);
                var schedule = CardSchedule.Create(card.Id, card.UserId, scheduler.Key,
                    ScheduleProgress.Start(scheduler, StudyCatalog.Parameters(topic), card.UpdatedAt));
                await cards.UpdateAsync(card, token);
                await schedules.AddAsync(schedule, token);
                accepted.Add(CardDto.From(card, catalog.GraderFor(card).Key, schedule));
            }
            return Result<IReadOnlyList<CardDto>>.Success(accepted);
        }, cancellationToken: ct);
    }
}
