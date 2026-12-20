using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;

/// <summary>
/// The Radar jobs (spec §7): on each tick, one CQRS command in a fresh scope, like the other modules' sweeps. A
/// failing tick is logged and the next one runs on time.
/// </summary>
public abstract class RadarTickService(IServiceProvider serviceProvider, TimeProvider timeProvider, ILogger logger) : BackgroundService
{
    protected abstract TimeSpan Interval { get; }

    /// <summary>What the tick did, for the log ("fetched", "scored"...).</summary>
    protected abstract string Done { get; }

    protected abstract ValueTask<Result<int>> TickAsync(ISender sender, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            try
            {
                await using var scope = serviceProvider.CreateAsyncScope();
                var result = await TickAsync(scope.ServiceProvider.GetRequiredService<ISender>(), stoppingToken).ConfigureAwait(false);
                if (result.IsSuccess && result.Value > 0) logger.LogInformation("Radar {Done} {Count}.", Done, result.Value);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Radar job failed: {Done}.", Done);
            }
        }
        while (await WaitAsync(timer, stoppingToken).ConfigureAwait(false));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            return await timer.WaitForNextTickAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
