using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UndoReview;

public sealed class UndoReviewCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, TimeProvider timeProvider)
    : CommandHandlerBase<UndoReviewCommand, CardDto>
{
    protected override async Task<Result<CardDto>> HandleAsync(UndoReviewCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var reviews = ctx.AcquireRepository<IReviewRepository>();
            var review = await reviews.FindForUserAsync(input.ReviewId, input.UserId, token);
            if (review is null || review.UndoneAt is not null) return Result<CardDto>.Failure([StudyErrors.ReviewNotFound]);
            var live = await reviews.ListLiveForCardAsync(review.CardId, token);
            if (live[^1].Id != review.Id) return Result<CardDto>.Failure([StudyErrors.NotLastReview]);

            var card = (await ctx.AcquireRepository<ICardRepository>().FindForUserAsync(review.CardId, input.UserId, token))!;
            var topic = (await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(card.TopicId, input.UserId, token))!;
            var scheduler = catalog.Scheduler(topic.SchedulerKey);
            if (scheduler is null) return Result<CardDto>.Failure([StudyErrors.UnknownScheduler]);

            review.Undo(timeProvider.GetUtcNow());
            await reviews.UpdateAsync(review, token);
            var schedules = ctx.AcquireRepository<ICardScheduleRepository>();
            await ScheduleRebuilder.RebuildAsync(schedules, reviews, scheduler, topic, [card], token);

            var schedule = await schedules.FindAsync(card.Id, scheduler.Key, token);
            return Result<CardDto>.Success(CardDto.From(card, catalog.GraderFor(card).Key, schedule));
        }, cancellationToken: ct);
    }
}
