using Pottmayer.Pandora.Modules.Radar.Application.Delivery;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Xunit;

namespace Pottmayer.Pandora.Modules.Radar.Tests;

public sealed class DeliveryTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private static UserRadar Radar(string frequency, short weekday = 1) =>
        UserRadar.Create(Guid.NewGuid(), RadarSettings.Default("Tech") with
        {
            DigestFrequency = frequency, DigestTime = new TimeOnly(8, 0), DigestWeekday = weekday,
        }, 0, TimeProvider.System).Value!;

    [Fact]
    public void A_daily_digest_is_due_once_its_local_time_passed()
    {
        var radar = Radar("daily");
        var before = new DateTimeOffset(2026, 12, 21, 10, 59, 0, TimeSpan.Zero); // 07:59 in São Paulo
        var after = new DateTimeOffset(2026, 12, 21, 11, 1, 0, TimeSpan.Zero);   // 08:01
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 11, 0, 0, TimeSpan.Zero), DigestSchedule.LatestSlot(radar, before, SaoPaulo));
        Assert.True(DigestSchedule.IsDue(radar, after, SaoPaulo, lastSentAt: before));
        Assert.False(DigestSchedule.IsDue(radar, after, SaoPaulo, lastSentAt: after.AddSeconds(-30)));
    }

    [Fact]
    public void A_weekly_digest_waits_for_its_weekday_and_off_never_comes()
    {
        var monday = Radar("weekly", weekday: 1);
        var wednesday = new DateTimeOffset(2026, 12, 23, 15, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 11, 0, 0, TimeSpan.Zero), DigestSchedule.LatestSlot(monday, wednesday, SaoPaulo));
        Assert.Null(DigestSchedule.LatestSlot(Radar("off"), wednesday, SaoPaulo));
    }
}
