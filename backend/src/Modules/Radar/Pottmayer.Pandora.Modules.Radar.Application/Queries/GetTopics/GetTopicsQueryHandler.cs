using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetTopics;

public sealed class GetTopicsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetTopicsQuery, IReadOnlyList<TopicDto>>
{
    protected override async Task<Result<IReadOnlyList<TopicDto>>> HandleAsync(GetTopicsQuery request, CancellationToken ct) =>
        Ok(await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            (IReadOnlyList<TopicDto>)[.. (await ctx.AcquireRepository<ITopicRepository>()
                .ListForUserAsync(request.Input.UserId, request.Input.RadarId, token)).Select(TopicDto.From)],
            cancellationToken: ct));
}
