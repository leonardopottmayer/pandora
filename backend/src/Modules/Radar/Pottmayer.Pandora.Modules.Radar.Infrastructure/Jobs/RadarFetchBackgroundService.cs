using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchDueSources;
using Pottmayer.Tars.Core.Mediator.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;

/// <summary>
/// The fetch job (spec §7): once a minute, every source whose interval has passed is fetched, deduplicated and
/// filtered. A <see cref="PeriodicTimer"/> drives a CQRS command in a fresh scope, like the other modules' sweeps.
/// </summary>
public sealed class RadarFetchBackgroundService(
    IServiceProvider serviceProvider,
    TimeProvider timeProvider,
    ILogger<RadarFetchBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = serviceProvider.CreateAsyncScope();
                var sent = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new FetchDueSourcesCommand(new FetchDueSourcesInput()), stoppingToken)
                    .ConfigureAwait(false);
                if (sent.IsSuccess && sent.Value > 0)
                    logger.LogInformation("Radar fetched {Count} new item(s).", sent.Value);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Radar fetch failed.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                    break;
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
