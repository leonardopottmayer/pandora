using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.SetTopicArchived;

public sealed class SetTopicArchivedCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SetTopicArchivedCommand, TopicDto>
{
    protected override async Task<Result<TopicDto>> HandleAsync(SetTopicArchivedCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            var topic = await topics.FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return Result<Topic>.Failure([StudyErrors.TopicNotFound]);
            topic.SetArchived(input.Archived, timeProvider);
            await topics.UpdateAsync(topic, token);
            return Result<Topic>.Success(topic);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(TopicDto.From(result.Value!));
    }
}
