using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;

namespace Pottmayer.Pandora.Modules.Radar.Application.Delivery;

/// <summary>When a radar's digest is due (§5.2): its time (and weekday) in the user's zone.</summary>
public static class DigestSchedule
{
    /// <summary>The latest slot at or before now, as an instant; null when the digest is off.</summary>
    /// <param name="daily">The briefing's schedule: every day at the digest time, whatever the digest's frequency.</param>
    public static DateTimeOffset? LatestSlot(UserRadar radar, DateTimeOffset now, TimeZoneInfo zone, bool daily = false)
    {
        if (!daily && radar.DigestFrequency == DigestFrequency.Off) return null;
        var local = TimeZoneInfo.ConvertTime(now, zone);
        var day = DateOnly.FromDateTime(local.DateTime);
        for (var back = 0; back < 8; back++)
        {
            var date = day.AddDays(-back);
            if (!daily && radar.DigestFrequency == DigestFrequency.Weekly && (int)date.DayOfWeek != radar.DigestWeekday) continue;
            var wall = date.ToDateTime(radar.DigestTime);
            var slot = new DateTimeOffset(wall, zone.GetUtcOffset(wall));
            if (slot <= now) return slot;
        }
        return null;
    }

    /// <summary>Due when the latest slot came after the last digest sent (or none was ever sent).</summary>
    public static bool IsDue(UserRadar radar, DateTimeOffset now, TimeZoneInfo zone, DateTimeOffset? lastSentAt, bool daily = false) =>
        LatestSlot(radar, now, zone, daily) is { } slot && (lastSentAt is null || lastSentAt < slot);

    /// <summary>
    /// §4.4: one entry per story. Rows come best first; each group is led by its best row and keeps the others (other
    /// sources of the same news). At most <paramref name="max"/> groups.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<FeedRow>> Group(IReadOnlyList<FeedRow> rows, int max) =>
        [.. rows.GroupBy(r => r.RadarItem.StoryId ?? r.RadarItem.Id).Select(g => (IReadOnlyList<FeedRow>)[.. g]).Take(max)];

    /// <summary>How far back a digest looks: a little more than its period.</summary>
    public static TimeSpan Window(UserRadar radar) => radar.DigestFrequency == DigestFrequency.Weekly ? TimeSpan.FromDays(8) : TimeSpan.FromDays(2);
}
