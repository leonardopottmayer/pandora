using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.AddTopicSource;

public sealed class AddTopicSourceCommandHandler(IUnitOfWorkFactory factory, SourceReader reader, TimeProvider timeProvider)
    : CommandHandlerBase<AddTopicSourceCommand, TopicSourceDto>
{
    protected override async Task<Result<TopicSourceDto>> HandleAsync(AddTopicSourceCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.Kind is not (TopicSource.Folder or TopicSource.Page)) return Fail([StudyErrors.SourceUnavailable]);

        var source = TopicSource.Create(input.TopicId, input.Kind == TopicSource.Folder, input.NotesId, input.IncludeChildren, timeProvider);
        var described = await reader.DescribeAsync(input.UserId, source, new Dictionary<Guid, long>(), ct);
        if (!described.Available) return Fail([StudyErrors.SourceUnavailable]);

        var saved = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token) is null)
                return Result.Failure([StudyErrors.TopicNotFound]);
            var sources = ctx.AcquireRepository<ITopicSourceRepository>();
            if ((await sources.ListForTopicAsync(input.TopicId, token)).Any(s => s.NotesId == input.NotesId))
                return Result.Failure([StudyErrors.SourceAlreadyAdded]);
            await sources.AddAsync(source, token);
            return Result.Success();
        }, cancellationToken: ct);

        return saved.IsFailure ? Fail([.. saved.Errors]) : Ok(described);
    }
}
