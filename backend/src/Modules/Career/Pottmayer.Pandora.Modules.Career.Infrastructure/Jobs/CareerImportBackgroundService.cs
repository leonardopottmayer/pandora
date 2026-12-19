using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Career.Application.Commands.RunImport;
using Pottmayer.Tars.Core.Mediator.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Infrastructure.Jobs;

/// <summary>
/// Reads the queued Career imports (spec §7.2), one per tick, every few seconds so the user sees the bell move soon
/// after sending; while there is a queue it goes on without waiting. A <see cref="PeriodicTimer"/> driving a CQRS
/// command in a fresh scope, like the other module jobs.
/// </summary>
public sealed class CareerImportBackgroundService(
    IServiceProvider serviceProvider,
    TimeProvider timeProvider,
    ILogger<CareerImportBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        while (!stoppingToken.IsCancellationRequested)
        {
            var readOne = false;
            try
            {
                await using var scope = serviceProvider.CreateAsyncScope();
                var run = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new RunImportCommand(), stoppingToken).ConfigureAwait(false);
                readOne = run.IsSuccess && run.Value;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Career import job failed.");
            }

            if (readOne) continue;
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
