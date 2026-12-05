using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Goals.Application.Reminders;
using Pottmayer.Tars.Core.Mediator.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Infrastructure.Jobs;

/// <summary>
/// Sends the goal reminders that are due (GO-15 to GO-17), once a minute: a <see cref="PeriodicTimer"/> driving
/// a CQRS command in a fresh scope, like the Agenda sweeps. The slot of the last reminder on each goal keeps a
/// tick that runs twice from sending twice.
/// </summary>
public sealed class GoalReminderSweepBackgroundService(
    IServiceProvider serviceProvider,
    TimeProvider timeProvider,
    ILogger<GoalReminderSweepBackgroundService> logger) : BackgroundService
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
                    .Send(new DispatchDueGoalRemindersCommand(new DispatchDueGoalRemindersInput()), stoppingToken)
                    .ConfigureAwait(false);
                if (sent.IsSuccess && sent.Value > 0)
                    logger.LogInformation("Sent {Count} goal reminder(s).", sent.Value);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Goal reminder sweep failed.");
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
