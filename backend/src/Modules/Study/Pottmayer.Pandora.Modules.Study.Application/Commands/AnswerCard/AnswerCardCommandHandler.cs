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

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.AnswerCard;

public sealed class AnswerCardCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, TimeProvider timeProvider)
    : CommandHandlerBase<AnswerCardCommand, AnswerDto>
{
    protected override async Task<Result<AnswerDto>> HandleAsync(AnswerCardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!RatingKeys.TryParse(input.Rating, out var rating)) return Fail([StudyErrors.InvalidRating]);
        Rating? suggested = null;
        if (input.SuggestedRating is not null)
        {
            if (!RatingKeys.TryParse(input.SuggestedRating, out var parsed)) return Fail([StudyErrors.InvalidRating]);
            suggested = parsed;
        }

        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var card = await ctx.AcquireRepository<ICardRepository>().FindForUserAsync(input.CardId, input.UserId, token);
            if (card is null) return Result<AnswerDto>.Failure([StudyErrors.CardNotFound]);
            if (card.Status != Card.Active) return Result<AnswerDto>.Failure([StudyErrors.CardNotActive]);
            var topic = await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(card.TopicId, input.UserId, token);
            var scheduler = catalog.Scheduler(topic!.SchedulerKey);
            if (scheduler is null) return Result<AnswerDto>.Failure([StudyErrors.UnknownScheduler]);

            var parameters = StudyCatalog.Parameters(topic);
            var schedules = ctx.AcquireRepository<ICardScheduleRepository>();
            var schedule = await schedules.FindAsync(card.Id, scheduler.Key, token);
            var before = schedule?.Progress() ?? ScheduleProgress.Start(scheduler, parameters, card.CreatedAt);
            // Whole microseconds, as PostgreSQL stores them, so a later replay lands on the same dates.
            var now = timeProvider.GetUtcNow();
            now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
            var after = before.Apply(scheduler, parameters, rating, now);

            if (schedule is null) await schedules.AddAsync(CardSchedule.Create(card.Id, card.UserId, scheduler.Key, after), token);
            else
            {
                schedule.Set(after);
                await schedules.UpdateAsync(schedule, token);
            }

            var review = Review.Create(input.UserId, card.Id, now, rating, catalog.GraderFor(card).Key, input.Answer, suggested, input.Feedback,
                input.DurationMs, scheduler.Key, before.State.DueAt, after.State.DueAt);
            await ctx.AcquireRepository<IReviewRepository>().AddAsync(review, token);
            return Result<AnswerDto>.Success(new AnswerDto(review.Id, after.State.DueAt, after.Reps, after.Lapses));
        }, cancellationToken: ct);
    }
}
