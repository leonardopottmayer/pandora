using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;

namespace Pottmayer.Pandora.Modules.Study.Application.Services;

/// <summary>The user's current day as UTC instants: what is due before <see cref="End"/> is due today.</summary>
public sealed record StudyDay(DateTimeOffset Now, DateTimeOffset Start, DateTimeOffset End, TimeZoneInfo Zone)
{
    public static async Task<StudyDay> ResolveAsync(IEffectiveTimeZoneResolver timeZones, Guid userId, TimeProvider time, CancellationToken ct)
    {
        var zone = await timeZones.ResolveAsync(userId, ct: ct);
        var now = time.GetUtcNow();
        var midnight = TimeZoneInfo.ConvertTime(now, zone).Date;
        return new StudyDay(now, At(midnight, zone), At(midnight.AddDays(1), zone), zone);
    }

    public DateOnly DateOf(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);

    private static DateTimeOffset At(DateTime local, TimeZoneInfo zone) => new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
}
