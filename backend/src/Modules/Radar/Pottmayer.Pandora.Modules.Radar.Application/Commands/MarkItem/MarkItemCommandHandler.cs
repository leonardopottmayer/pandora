using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.MarkItem;

public sealed class MarkItemCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<MarkItemCommand, FeedItemDto>
{
    protected override async Task<Result<FeedItemDto>> HandleAsync(MarkItemCommand request, CancellationToken ct)
    {
        var i = request.Input;
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
            var radarItem = await radarItems.FindForUserAsync(i.RadarItemId, i.UserId, token);
            if (radarItem is null) return Result<FeedItemDto>.Failure([RadarErrors.ItemNotFound]);
            var marked = radarItem.Mark(i.Feedback, i.ClearFeedback, i.Saved, i.Read, timeProvider);
            if (marked.IsFailure) return Result<FeedItemDto>.Failure([.. marked.Errors]);
            await radarItems.UpdateAsync(radarItem, token);

            var item = (await ctx.AcquireRepository<IItemRepository>().GetByIdAsync(radarItem.ItemId, token))!;
            var source = radarItem.SourceId is { } sid ? await ctx.AcquireRepository<ISourceRepository>().GetByIdAsync(sid, token) : null;
            return Result<FeedItemDto>.Success(FeedItemDto.From(new FeedRow(radarItem, item, source?.Name, source?.IconUrl, item.Plugin)));
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
