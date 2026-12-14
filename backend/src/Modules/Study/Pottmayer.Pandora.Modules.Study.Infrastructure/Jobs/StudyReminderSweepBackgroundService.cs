using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Study.Application.Reminders;
using Pottmayer.Tars.Core.Mediator.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Infrastructure.Jobs;

/// <summary>
/// Sends the daily study reminders that are due (spec §9), once a minute: a <see cref="PeriodicTimer"/> driving
/// a CQRS command in a fresh scope, like the Goals sweep. The slot of the last reminder in the settings keeps a
/// tick that runs twice from sending twice.
/// </summary>
public sealed class StudyReminderSweepBackgroundService(
    IServiceProvider serviceProvider,
    TimeProvider timeProvider,
    ILogger<StudyReminderSweepBackgroundService> logger) : BackgroundService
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
                    .Send(new DispatchDueStudyRemindersCommand(new DispatchDueStudyRemindersInput()), stoppingToken)
                    .ConfigureAwait(false);
                if (sent.IsSuccess && sent.Value > 0)
                    logger.LogInformation("Sent {Count} study reminder(s).", sent.Value);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Study reminder sweep failed.");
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
