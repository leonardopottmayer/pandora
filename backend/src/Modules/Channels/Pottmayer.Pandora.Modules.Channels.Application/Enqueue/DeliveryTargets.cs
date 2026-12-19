using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Channels.Application.Enqueue;

/// <summary>A channel a notification goes out on, with the address and language linked there (none for the app).</summary>
public sealed record DeliveryTarget(Channel Channel, string Address, string? Locale);

/// <summary>
/// Which channels a user's notification of a category goes out on: the caller's explicit list, else the
/// user's saved preference, else every channel they can receive on. The app is always receivable.
/// </summary>
/// <remarks>
/// The channel decision is a join between the preference and the addresses the user actually has
/// verified and enabled, read in one unit of work. An address the user cannot receive on is dropped
/// silently: a preference for Telegram is moot until a chat is linked.
///
/// Quiet hours are the last gate: if the user is inside their "do not disturb" window (evaluated in their
/// own time zone) and set it to suppress, email and Telegram are dropped. The bell is silent by nature,
/// so it is never suppressed.
/// </remarks>
public sealed class DeliveryTargets(
    IUnitOfWorkFactory factory,
    IEffectiveTimeZoneResolver timeZones,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<DeliveryTarget>> ResolveAsync(
        Guid userId, string category, IReadOnlyList<string>? explicitChannels, CancellationToken ct)
    {
        var (targets, setting) = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, async (context, token) =>
        {
            var preferenceRepo = context.AcquireRepository<INotificationPreferenceRepository>();
            var userChannels = context.AcquireRepository<IUserChannelRepository>();
            var settings = context.AcquireRepository<IUserNotificationSettingRepository>();

            // The addresses the user can actually receive on, keyed by channel; the app needs none.
            var usable = (await userChannels.GetByUserAsync(userId, token))
                .Where(c => c.IsUsable)
                .ToDictionary(c => c.Channel, c => new DeliveryTarget(c.Channel, c.Address.Value, c.Locale));
            usable[Channel.App] = new DeliveryTarget(Channel.App, string.Empty, null);

            IReadOnlyList<Channel> wanted;
            if (explicitChannels is not null)
            {
                // An explicit override wins over any saved preference — including an empty list, which
                // means "send nowhere".
                wanted = ParseChannels(explicitChannels);
            }
            else
            {
                var preference = await preferenceRepo.FindAsync(userId, category, token);
                // No row means "no choice made": default to everything usable, so a notification is
                // never silently dropped for lack of a setting. An empty row is a deliberate mute.
                wanted = preference is not null ? preference.ResolvedChannels() : [.. usable.Keys];
            }

            var resolved = wanted.Where(usable.ContainsKey).Select(c => usable[c]).ToList();

            // Only read the settings row when there is something quiet hours could suppress.
            var setting = resolved.Any(t => t.Channel != Channel.App)
                ? await settings.FindByUserAsync(userId, token)
                : null;

            return (resolved, setting);
        }, cancellationToken: ct);

        if (await IsSuppressedByQuietHoursAsync(userId, setting, ct))
            return [.. targets.Where(t => t.Channel == Channel.App)];

        return targets;
    }

    /// <summary>
    /// Whether the user's quiet hours are set to suppress right now. Resolves the user's effective zone
    /// (their preference, else the configured account default, else UTC) so the wall-clock window is
    /// compared against their local time — a user with no preferences row (e.g. Telegram-only) is no
    /// longer judged against UTC, which would slide the window by their offset.
    /// </summary>
    private async Task<bool> IsSuppressedByQuietHoursAsync(
        Guid userId, UserNotificationSetting? setting, CancellationToken ct)
    {
        if (setting is null || !setting.QuietHoursEnabled)
            return false;

        var zone = await timeZones.ResolveAsync(userId, ct: ct);
        var localNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone);
        return setting.ShouldSuppress(TimeOnly.FromTimeSpan(localNow.TimeOfDay));
    }

    private static IReadOnlyList<Channel> ParseChannels(IReadOnlyList<string> values)
    {
        var channels = new List<Channel>();
        foreach (var value in values)
        {
            if (Channel.TryFromValue(value, out var channel) && !channels.Contains(channel))
                channels.Add(channel);
        }

        return channels;
    }
}
