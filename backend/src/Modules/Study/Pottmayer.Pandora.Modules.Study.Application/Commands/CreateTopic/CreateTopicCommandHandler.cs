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

        var created = Topic.Create(input.UserId,
            new TopicSettings(input.Name, input.Description, input.Icon, input.Color,
                input.NewCardsPerDay ?? Topic.DefaultNewCardsPerDay, input.ReviewsPerDay ?? Topic.DefaultReviewsPerDay),
            scheduler.Key, scheduler.DefaultParameters.ToJsonString(), timeProvider);
        if (created.IsFailure) return Fail([.. created.Errors]);

        await factory.ExecuteAsync(StudyModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<ITopicRepository>().AddAsync(created.Value!, token), cancellationToken: ct);
        return Ok(TopicDto.From(created.Value!));
    }
}
