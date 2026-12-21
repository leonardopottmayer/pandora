using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetItems;

public sealed class GetItemsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetItemsQuery, IReadOnlyList<FeedItemDto>>
{
    public const int MaxTake = 100;

    protected override async Task<Result<IReadOnlyList<FeedItemDto>>> HandleAsync(GetItemsQuery request, CancellationToken ct)
    {
        var i = request.Input;
        var filter = new FeedFilter(
            i.RadarId, i.SourceId, i.Tag, i.UnreadOnly, i.SavedOnly, i.ShowHidden, Math.Max(0, i.Skip), i.Take is > 0 and <= MaxTake ? i.Take : 50, i.ReleasesOnly);
        return Ok(await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            (IReadOnlyList<FeedItemDto>)[.. (await ctx.AcquireRepository<IRadarItemRepository>().ListFeedAsync(i.UserId, filter, token)).Select(FeedItemDto.From)],
            cancellationToken: ct));
    }
}
