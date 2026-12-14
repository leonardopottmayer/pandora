using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetToday;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Reminders;

/// <summary>
/// The scan behind the daily reminder (spec §9). For each user whose reminder time passed in their zone, it counts
/// today's session (the Today screen's number, limits applied) and publishes one <see cref="NotifyUserRequested"/>
/// when there is something to review. The day is recorded as handled in the same unit of work as the notification,
/// so a second run of the tick sends nothing.
/// </summary>
public sealed class DispatchDueStudyRemindersCommandHandler(
    IUnitOfWorkFactory factory,
    IIntegrationEventBus bus,
    StudyCatalog catalog,
    IEffectiveTimeZoneResolver timeZones,
    IUserPreferencesReader preferences,
    TimeProvider timeProvider)
    : CommandHandlerBase<DispatchDueStudyRemindersCommand, int>
{
    private const string TemplateKey = "study.reminder.due";

    protected override async Task<Result<int>> HandleAsync(DispatchDueStudyRemindersCommand request, CancellationToken ct)
    {
        var enabled = await factory.ExecuteAsync(StudyModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IStudySettingsRepository>().ListWithReminderAsync(token), cancellationToken: ct);

        var sent = 0;
        foreach (var candidate in enabled)
        {
            var day = await StudyDay.ResolveAsync(timeZones, candidate.UserId, timeProvider, ct);
            if (candidate.DueReminder(day.Now, day.Zone) is not { } slot) continue;

            var today = await GetTodayQueryHandler.LoadAsync(factory, catalog, day, candidate.UserId, topicId: null, ct);
            var pt = (await preferences.GetAsync(candidate.UserId, ct))?.Language?.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ?? true;

            sent += await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
            {
                var repository = ctx.AcquireRepository<IStudySettingsRepository>();
                var settings = await repository.FindForUserAsync(candidate.UserId, token);
                if (settings?.DueReminder(day.Now, day.Zone) != slot) return 0;

                settings.MarkReminded(slot);
                await repository.UpdateAsync(settings, token);
                if (today.Cards.Count == 0) return 0;

                await bus.PublishAsync(Build(candidate.UserId, today, pt, day.Now), token);
                return 1;
            }, cancellationToken: ct);
        }

        return Ok(sent);
    }

    private static NotifyUserRequested Build(Guid userId, TodayDto today, bool pt, DateTimeOffset now) =>
        new(
            EventId: Guid.CreateVersion7(),
            OccurredAt: now,
            UserId: userId,
            Category: StudyCategories.Reminder,
            TemplateKey: TemplateKey,
            Locale: null, // Channels renders in the user's channel locale.
            Channels: null,
            Payload: new Dictionary<string, string> { ["summary"] = Summary(today.Cards.Count, pt), ["detail"] = Detail(today) },
            CorrelationId: Guid.CreateVersion7());

    internal static string Summary(int count, bool pt) => pt
        ? count == 1 ? "1 card para revisar hoje" : $"{count} cards para revisar hoje"
        : count == 1 ? "1 card to review today" : $"{count} cards to review today";

    /// <summary>One line per topic with something today, e.g. "Redes: 5".</summary>
    internal static string Detail(TodayDto today) =>
        string.Join('\n', today.Topics.Where(t => t.Due + t.New > 0).Select(t => $"{t.Name}: {t.Due + t.New}"));
}
