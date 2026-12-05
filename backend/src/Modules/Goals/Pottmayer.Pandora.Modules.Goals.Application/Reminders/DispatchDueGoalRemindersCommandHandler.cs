using System.Globalization;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Goals.Domain.Services;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Reminders;

/// <summary>
/// The scan behind the goal reminders. For each active goal with times, it finds the slot due now in the user's
/// zone (GO-15, GO-17), skips a goal already done (GO-16) and publishes one <see cref="NotifyUserRequested"/> with
/// the GO-19 buttons. The slot is recorded on the goal in the same unit of work, so a fire is never recorded
/// without its notification, and a second run of the tick sends nothing.
/// </summary>
public sealed class DispatchDueGoalRemindersCommandHandler(
    IUnitOfWorkFactory factory,
    IIntegrationEventBus bus,
    IEffectiveTimeZoneResolver timeZones,
    IUserPreferencesReader preferences,
    TimeProvider timeProvider)
    : CommandHandlerBase<DispatchDueGoalRemindersCommand, int>
{
    private const string TemplateKey = "goals.reminder.due";

    protected override async Task<Result<int>> HandleAsync(DispatchDueGoalRemindersCommand request, CancellationToken ct)
    {
        var sent = await factory.ExecuteAsync(GoalsModule.DatabaseKey, async (ctx, token) =>
        {
            var goals = ctx.AcquireRepository<IGoalRepository>();
            var entries = ctx.AcquireRepository<IGoalEntryRepository>();
            var now = timeProvider.GetUtcNow();
            var count = 0;

            foreach (var mine in (await goals.ListWithRemindersAsync(token)).GroupBy(g => g.UserId))
            {
                var zone = await timeZones.ResolveAsync(mine.Key, ct: token);
                var prefs = await preferences.GetAsync(mine.Key, token);
                var weekStartsOn = prefs?.WeekStartsOn ?? DayOfWeek.Monday;
                var pt = prefs?.Language?.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ?? true;
                var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);

                foreach (var goal in mine)
                {
                    if (GoalProgress.DueReminder(goal, now, zone) is not { } slot) continue;

                    var (from, to) = GoalProgress.PeriodOf(goal, today, weekStartsOn);
                    var inPeriod = await entries.ListAsync(goal.UserId, from, today < to ? today : to, goal.Id, token);
                    goal.MarkReminded(slot);
                    await goals.UpdateAsync(goal, token);
                    if (GoalProgress.IsDone(goal, inPeriod, today)) continue;

                    await bus.PublishAsync(Build(goal, inPeriod, today, pt, now), token);
                    count++;
                }
            }

            return count;
        }, cancellationToken: ct);

        return Ok(sent);
    }

    private static NotifyUserRequested Build(Goal goal, IReadOnlyCollection<GoalEntry> inPeriod, DateOnly today, bool pt, DateTimeOffset now) =>
        new(
            EventId: Guid.CreateVersion7(),
            OccurredAt: now,
            UserId: goal.UserId,
            Category: GoalsCategories.Reminder,
            TemplateKey: TemplateKey,
            Locale: null, // Channels renders in the user's channel locale.
            Channels: null,
            Payload: new Dictionary<string, string> { ["name"] = goal.Name, ["detail"] = Detail(goal, inPeriod, today, pt) },
            CorrelationId: Guid.CreateVersion7(),
            Buttons: Buttons(goal, pt));

    /// <summary>GO-19: the buttons by kind; a measured value has none (the user replies with the number).</summary>
    internal static IReadOnlyList<NotificationButton> Buttons(Goal goal, bool pt)
    {
        NotificationButton Log(string label, decimal value) =>
            new(GoalButtonPayload.OwnerModule, GoalButtonPayload.LogAction, label, GoalButtonPayload.For(goal.Id, value));

        if (goal.Kind == GoalKind.Check) return [Log(pt ? "✓ Feito" : "✓ Done", 1)];
        if (goal.Kind == GoalKind.Scale) return [.. Enumerable.Range(1, 5).Select(n => Log(n.ToString(CultureInfo.InvariantCulture), n))];
        if (goal.Kind == GoalKind.Measured) return [];
        var unit = Unit(goal);
        return [.. goal.QuickValues.Select(v => Log($"+{Number(v, pt)}{unit}", v))];
    }

    private static string Detail(Goal goal, IReadOnlyCollection<GoalEntry> inPeriod, DateOnly today, bool pt)
    {
        if (goal.Kind == GoalKind.Measured) return pt ? "Responda com o valor de hoje." : "Reply with today's value.";
        if (goal.Kind == GoalKind.Scale) return pt ? "Como foi hoje, de 1 a 5?" : "How was today, from 1 to 5?";
        if (goal.Kind == GoalKind.Check || goal.Rule != GoalRule.AtLeast || GoalProgress.TargetOn(goal, today) is not { } target)
            return string.Empty;

        var left = target.Target - (GoalProgress.Aggregate(goal.Kind, GoalProgress.Chronological(inPeriod)) ?? 0);
        return pt ? $"Faltam {Number(left, pt)}{Unit(goal)}." : $"{Number(left, pt)}{Unit(goal)} to go.";
    }

    private static string Unit(Goal goal) => goal.Kind == GoalKind.Duration ? " min" : goal.Unit is { } u ? $" {u}" : string.Empty;

    private static string Number(decimal value, bool pt) => value.ToString("0.##", CultureInfo.GetCultureInfo(pt ? "pt-BR" : "en"));
}
