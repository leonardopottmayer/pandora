using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetRadars;

public sealed class GetRadarsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetRadarsQuery, IReadOnlyList<RadarDto>>
{
    protected override async Task<Result<IReadOnlyList<RadarDto>>> HandleAsync(GetRadarsQuery request, CancellationToken ct) =>
        Ok(await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            (IReadOnlyList<RadarDto>)[.. (await ctx.AcquireRepository<IRadarRepository>().ListForUserAsync(request.Input.UserId, token)).Select(RadarDto.From)],
            cancellationToken: ct));
}
