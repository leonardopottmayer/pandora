using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;

namespace Pottmayer.Pandora.Modules.Whiteboards.Infrastructure.Jobs;

/// <summary>
/// Syncs the system packs once, at startup. A failure is logged, not fatal: boards keep the packs already stored, and
/// the next restart tries again.
/// </summary>
internal sealed class SystemPackSyncService(IServiceScopeFactory scopeFactory, ILogger<SystemPackSyncService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<SystemPackSync>().RunAsync(stoppingToken);
            if (result.Created.Count + result.Updated.Count + result.Retired.Count > 0)
                logger.LogInformation(
                    "System packs synced. Created: {Created}. Updated: {Updated}. Retired: {Retired}.",
                    string.Join(", ", result.Created), string.Join(", ", result.Updated), string.Join(", ", result.Retired));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The system pack sync failed.");
        }
    }
}
