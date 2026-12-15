using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateCard;

public sealed class UpdateCardCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, CardInputs inputs, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateCardCommand, CardDto>
{
    protected override async Task<Result<CardDto>> HandleAsync(UpdateCardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (inputs.CheckGrader(input.GraderKey) is { } graderError) return Fail([graderError]);
        var (version, sourceError) = await inputs.SourceVersionAsync(input.UserId, input.SourcePageId, ct);
        if (sourceError is not null) return Fail([sourceError]);

        var result = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var cards = ctx.AcquireRepository<ICardRepository>();
            var card = await cards.FindForUserAsync(input.CardId, input.UserId, token);
            if (card is null) return Result<(Card, CardSchedule?)>.Failure([StudyErrors.CardNotFound]);
            var kind = catalog.Kind(card.Kind);
            if (kind is null) return Result<(Card, CardSchedule?)>.Failure([StudyErrors.UnknownCardKind]);

            // Keep the version the card was made from while the page stays the same.
            var pageVersion = input.SourcePageId == card.SourcePageId ? card.SourcePageVersion : version;
            var updated = card.Update(kind, input.Content, input.GraderKey, input.SourcePageId, pageVersion, timeProvider);
            if (updated.IsFailure) return Result<(Card, CardSchedule?)>.Failure(updated.Errors);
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
