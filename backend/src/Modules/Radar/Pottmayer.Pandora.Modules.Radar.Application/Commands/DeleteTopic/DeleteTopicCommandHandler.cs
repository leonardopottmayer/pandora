using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteTopic;

public sealed class DeleteTopicCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteTopicCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteTopicCommand request, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            var topic = await topics.FindForUserAsync(request.Input.TopicId, request.Input.UserId, token);
            if (topic is null) return Result<bool>.Failure([RadarErrors.TopicNotFound]);
            await topics.RemoveAsync(topic, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}
