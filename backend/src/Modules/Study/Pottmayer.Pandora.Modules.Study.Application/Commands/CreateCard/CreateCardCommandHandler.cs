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

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.CreateCard;

public sealed class CreateCardCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, CardInputs inputs, TimeProvider timeProvider)
    : CommandHandlerBase<CreateCardCommand, CardDto>
{
    protected override async Task<Result<CardDto>> HandleAsync(CreateCardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var kind = catalog.Kind(input.Kind);
        if (kind is null) return Fail([StudyErrors.UnknownCardKind]);
        if (inputs.CheckGrader(input.GraderKey) is { } graderError) return Fail([graderError]);
        var (version, sourceError) = await inputs.SourceVersionAsync(input.UserId, input.SourcePageId, ct);
        if (sourceError is not null) return Fail([sourceError]);

        var result = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topic = await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return Result<(Card, CardSchedule)>.Failure([StudyErrors.TopicNotFound]);
            var scheduler = catalog.Scheduler(topic.SchedulerKey);
            if (scheduler is null) return Result<(Card, CardSchedule)>.Failure([StudyErrors.UnknownScheduler]);

            var created = Card.Create(input.UserId, topic.Id, kind, input.Content, input.GraderKey, input.SourcePageId, version, timeProvider);
            if (created.IsFailure) return Result<(Card, CardSchedule)>.Failure(created.Errors);
            var card = created.Value!;
            var schedule = CardSchedule.Create(card.Id, card.UserId, scheduler.Key,
                ScheduleProgress.Start(scheduler, StudyCatalog.Parameters(topic), card.CreatedAt));

            await ctx.AcquireRepository<ICardRepository>().AddAsync(card, token);
            await ctx.AcquireRepository<ICardScheduleRepository>().AddAsync(schedule, token);
            return Result<(Card, CardSchedule)>.Success((card, schedule));
        }, cancellationToken: ct);

        if (result.IsFailure) return Fail([.. result.Errors]);
        var (saved, savedSchedule) = result.Value;
        return Ok(CardDto.From(saved, catalog.GraderFor(saved).Key, savedSchedule));
    }
}
