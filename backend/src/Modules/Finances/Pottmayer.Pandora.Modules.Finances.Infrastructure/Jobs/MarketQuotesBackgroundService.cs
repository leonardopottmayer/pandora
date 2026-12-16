using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunMarketQuotes;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Mediator.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Infrastructure.Jobs;

/// <summary>
/// Refreshes every user's quoted and curve-valued positions once a day after the B3 closes (19:00 in Brasília).
/// Checks hourly, so a process started after 19:00 still runs that day; the run itself is idempotent.
/// </summary>
public sealed class MarketQuotesBackgroundService(
    IServiceProvider serviceProvider,
    TimeProvider timeProvider,
    ILogger<MarketQuotesBackgroundService> logger) : BackgroundService
{
    private const int RunAtHour = 19;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeZoneInfo MarketZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private DateOnly? _lastRun;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        do
        {
            try
            {
                var local = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), MarketZone);
                var day = DateOnly.FromDateTime(local.DateTime);
                if (local.Hour >= RunAtHour && _lastRun != day)
                {
                    await using var scope = serviceProvider.CreateAsyncScope();
                    var result = await scope.ServiceProvider.GetRequiredService<ISender>()
                        .Send(new RunMarketQuotesCommand(new RunMarketQuotesInput()), stoppingToken);
                    _lastRun = day;
                    logger.LogInformation("Market quotes wrote {Count} position value(s).", result.Value);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Market quotes job failed.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}
