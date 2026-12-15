using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.RemoveTopicSource;

public sealed class RemoveTopicSourceCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<RemoveTopicSourceCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RemoveTopicSourceCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token) is null)
                return Result<bool>.Failure([StudyErrors.TopicNotFound]);
            var sources = ctx.AcquireRepository<ITopicSourceRepository>();
            var source = (await sources.ListForTopicAsync(input.TopicId, token)).FirstOrDefault(s => s.Id == input.SourceId);
            if (source is null) return Result<bool>.Failure([StudyErrors.SourceNotFound]);
            await sources.RemoveAsync(source, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
