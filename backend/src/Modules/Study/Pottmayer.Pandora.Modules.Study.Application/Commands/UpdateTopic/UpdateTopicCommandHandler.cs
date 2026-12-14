using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.UpdateTopic;

public sealed class UpdateTopicCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateTopicCommand, TopicDto>
{
    protected override async Task<Result<TopicDto>> HandleAsync(UpdateTopicCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var scheduler = catalog.Scheduler(input.SchedulerKey);
        if (scheduler is null) return Fail([StudyErrors.UnknownScheduler]);

        var result = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            var topic = await topics.FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return Result<Topic>.Failure([StudyErrors.TopicNotFound]);
            if (!Topic.CanMoveUnder(await topics.ListForUserAsync(input.UserId, token), topic.Id, input.ParentId))
                return Result<Topic>.Failure([StudyErrors.InvalidParent]);

            var updated = topic.Update(
                new TopicSettings(input.Name, input.Description, input.Icon, input.Color, input.NewCardsPerDay, input.ReviewsPerDay), timeProvider);
            if (updated.IsFailure) return Result<Topic>.Failure(updated.Errors);
            if (topic.ParentId != input.ParentId) topic.MoveTo(input.ParentId, timeProvider);

            if (scheduler.Key != topic.SchedulerKey)
            {
                topic.SwitchScheduler(scheduler.Key, scheduler.DefaultParameters.ToJsonString(), timeProvider);
                var cards = await ctx.AcquireRepository<ICardRepository>().ListForTopicAsync(topic.Id, token);
                await ScheduleRebuilder.RebuildAsync(ctx.AcquireRepository<ICardScheduleRepository>(),
                    ctx.AcquireRepository<IReviewRepository>(), scheduler, topic, cards, token);
            }

            await topics.UpdateAsync(topic, token);
            return Result<Topic>.Success(topic);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(TopicDto.From(result.Value!));
    }
}
