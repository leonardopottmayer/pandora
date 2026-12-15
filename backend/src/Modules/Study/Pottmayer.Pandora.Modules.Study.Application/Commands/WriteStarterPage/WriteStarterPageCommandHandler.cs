using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopics;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.WriteStarterPage;

public sealed class WriteStarterPageCommandHandler(
    ISender sender, ITextCompletion completion, INoteStudySource notes, SourceReader reader, IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<WriteStarterPageCommand, TopicSourceDto>
{
    protected override async Task<Result<TopicSourceDto>> HandleAsync(WriteStarterPageCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var topics = await sender.Send(new GetTopicsQuery(new GetTopicsInput(input.UserId)), ct);
        if (topics.IsFailure) return Fail([.. topics.Errors]);
        var topic = topics.Value!.FirstOrDefault(t => t.Id == input.TopicId);
        if (topic is null) return Fail([StudyErrors.TopicNotFound]);

        var reply = await completion.CompleteAsync(input.UserId, Trails.PageInstruction, Trails.PageInput(topic, topics.Value!), ct);
        if (reply.IsFailure) return Fail([.. reply.Errors]);
        var body = CardGeneration.Unfence(reply.Value!);
        if (string.IsNullOrWhiteSpace(body)) return Fail([StudyErrors.InvalidStarterPage]);

        var page = await notes.CreatePageAsync(input.UserId, topic.Name, body, input.FolderId, ct);
        if (page.IsFailure) return Fail([.. page.Errors]);

        var source = TopicSource.Create(topic.Id, isFolder: false, page.Value, includeChildren: false, timeProvider);
        await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
            await ctx.AcquireRepository<ITopicSourceRepository>().AddAsync(source, token), cancellationToken: ct);
        return Ok(await reader.DescribeAsync(input.UserId, source, new Dictionary<Guid, long>(), ct));
    }
}
