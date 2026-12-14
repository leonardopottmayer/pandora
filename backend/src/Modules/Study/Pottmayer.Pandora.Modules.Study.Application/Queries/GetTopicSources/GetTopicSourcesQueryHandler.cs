using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetTopicSources;

public sealed class GetTopicSourcesQueryHandler(IUnitOfWorkFactory factory, SourceReader reader)
    : QueryHandlerBase<GetTopicSourcesQuery, IReadOnlyList<TopicSourceDto>>
{
    protected override async Task<Result<IReadOnlyList<TopicSourceDto>>> HandleAsync(GetTopicSourcesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
            await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token) is null
                ? null
                : new
                {
                    Sources = await ctx.AcquireRepository<ITopicSourceRepository>().ListForTopicAsync(input.TopicId, token),
                    Seen = (await ctx.AcquireRepository<ISourcePageRepository>().ListForTopicAsync(input.TopicId, token))
                        .ToDictionary(p => p.PageId, p => p.VersionSeen),
                },
            cancellationToken: ct);
        if (found is null) return Fail([StudyErrors.TopicNotFound]);

        var dtos = new List<TopicSourceDto>(found.Sources.Count);
        foreach (var source in found.Sources) dtos.Add(await reader.DescribeAsync(input.UserId, source, found.Seen, ct));
        return Ok(dtos);
    }
}
