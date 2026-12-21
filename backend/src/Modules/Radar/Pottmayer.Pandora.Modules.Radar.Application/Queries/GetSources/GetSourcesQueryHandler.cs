using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetSources;

public sealed class GetSourcesQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetSourcesQuery, IReadOnlyList<SourceDto>>
{
    protected override async Task<Result<IReadOnlyList<SourceDto>>> HandleAsync(GetSourcesQuery request, CancellationToken ct) =>
        Ok(await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            (IReadOnlyList<SourceDto>)[.. (await ctx.AcquireRepository<ISourceRepository>()
                .ListForUserAsync(request.Input.UserId, request.Input.RadarId, token)).Select(SourceDto.From)],
            cancellationToken: ct));
}
