using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.CleanupItems;

/// <summary>Saved items and items with feedback stay: they are the user's and the AI's examples.</summary>
public sealed class CleanupItemsCommandHandler(IUnitOfWorkFactory factory, IOptions<RadarOptions> options, TimeProvider timeProvider)
    : CommandHandlerBase<CleanupItemsCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(CleanupItemsCommand request, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        var retention = now.AddDays(-options.Value.RetentionDays);
        var touched = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var items = ctx.AcquireRepository<IItemRepository>();
            return await ctx.AcquireRepository<IRadarItemRepository>().DeleteExpiredAsync(retention, token)
                + await items.DeleteOrphansAsync(retention, token)
                + await items.ClearContentAsync(now.AddDays(-options.Value.ContentRetentionDays), token);
        }, cancellationToken: ct);
        return Ok(touched);
    }
}
