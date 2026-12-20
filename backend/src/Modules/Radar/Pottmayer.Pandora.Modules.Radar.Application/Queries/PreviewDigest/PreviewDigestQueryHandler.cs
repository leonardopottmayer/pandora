using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Delivery;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.PreviewDigest;

public sealed class PreviewDigestQueryHandler(IUnitOfWorkFactory factory, RadarFlags flags, TimeProvider timeProvider)
    : QueryHandlerBase<PreviewDigestQuery, IReadOnlyList<FeedItemDto>>
{
    protected override async Task<Result<IReadOnlyList<FeedItemDto>>> HandleAsync(PreviewDigestQuery request, CancellationToken ct)
    {
        var aiOn = await flags.IsOnAsync(RadarFeatures.Ai, ct);
        var rows = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radar = await ctx.AcquireRepository<IRadarRepository>().FindForUserAsync(request.Input.RadarId, request.Input.UserId, token);
            if (radar is null) return null;
            var rows = await ctx.AcquireRepository<IRadarItemRepository>().ListDigestAsync(
                radar.Id, timeProvider.GetUtcNow() - DigestSchedule.Window(radar), aiOn, radar.DigestMaxItems * 3, token);
            // One entry per story, as the digest sends it.
            return (IReadOnlyList<Domain.Ports.Repositories.FeedRow>)[.. DigestSchedule.Group(rows, radar.DigestMaxItems).Select(g => g[0])];
        }, cancellationToken: ct);
        return rows is null ? Fail([RadarErrors.NotFound]) : Ok((IReadOnlyList<FeedItemDto>)[.. rows.Select(FeedItemDto.From)]);
    }
}
