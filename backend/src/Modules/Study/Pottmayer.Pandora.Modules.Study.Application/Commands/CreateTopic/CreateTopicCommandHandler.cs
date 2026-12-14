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

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.CreateTopic;

public sealed class CreateTopicCommandHandler(IUnitOfWorkFactory factory, StudyCatalog catalog, TimeProvider timeProvider)
    : CommandHandlerBase<CreateTopicCommand, TopicDto>
{
    protected override async Task<Result<TopicDto>> HandleAsync(CreateTopicCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var scheduler = catalog.Scheduler(input.SchedulerKey ?? FsrsScheduler.SchedulerKey);
        if (scheduler is null) return Fail([StudyErrors.UnknownScheduler]);

        var created = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            if (!Topic.CanMoveUnder(await topics.ListForUserAsync(input.UserId, token), null, input.ParentId))
                return Result<Topic>.Failure([StudyErrors.InvalidParent]);

            // Limits left out come from the user's settings.
            var settings = await ctx.AcquireRepository<IStudySettingsRepository>().FindForUserAsync(input.UserId, token);
            var topic = Topic.Create(input.UserId,
                new TopicSettings(input.Name, input.Description, input.Icon, input.Color,
                    input.NewCardsPerDay ?? settings?.DefaultNewCardsPerDay ?? Topic.DefaultNewCardsPerDay,
                    input.ReviewsPerDay ?? settings?.DefaultReviewsPerDay ?? Topic.DefaultReviewsPerDay),
                scheduler.Key, scheduler.DefaultParameters.ToJsonString(), timeProvider);
            if (topic.IsFailure) return topic;
            topic.Value!.MoveTo(input.ParentId, timeProvider);
            await topics.AddAsync(topic.Value!, token);
            return topic;
        }, cancellationToken: ct);
        return created.IsFailure ? Fail([.. created.Errors]) : Ok(TopicDto.From(created.Value!));
    }
}
