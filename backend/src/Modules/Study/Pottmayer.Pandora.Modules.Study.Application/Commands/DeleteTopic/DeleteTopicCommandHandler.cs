using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteTopic;

public sealed class DeleteTopicCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteTopicCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteTopicCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            var topic = await topics.FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return Result<bool>.Failure([StudyErrors.TopicNotFound]);
            // The children go with it through ON DELETE CASCADE.
            await topics.RemoveAsync(topic, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
