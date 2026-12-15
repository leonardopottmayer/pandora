using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.SetCardStatus;

public sealed class SetCardStatusCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, TimeProvider timeProvider)
    : CommandHandlerBase<SetCardStatusCommand, CardDto>
{
    protected override async Task<Result<CardDto>> HandleAsync(SetCardStatusCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var cards = ctx.AcquireRepository<ICardRepository>();
            var card = await cards.FindForUserAsync(input.CardId, input.UserId, token);
            if (card is null) return Result<(Card, CardSchedule?)>.Failure([StudyErrors.CardNotFound]);
            var set = card.SetStatus(input.Status, timeProvider);
            if (set.IsFailure) return Result<(Card, CardSchedule?)>.Failure(set.Errors);
            await cards.UpdateAsync(card, token);

            var topic = await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(card.TopicId, input.UserId, token);
            var schedule = await ctx.AcquireRepository<ICardScheduleRepository>().FindAsync(card.Id, topic!.SchedulerKey, token);
            return Result<(Card, CardSchedule?)>.Success((card, schedule));
        }, cancellationToken: ct);

        if (result.IsFailure) return Fail([.. result.Errors]);
        var (saved, schedule) = result.Value;
        return Ok(CardDto.From(saved, catalog.GraderFor(saved).Key, schedule));
    }
}
