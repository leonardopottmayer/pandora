using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Xunit;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class StudySettingsTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    // 08:10 in São Paulo (UTC-3).
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 11, 10, 0, TimeSpan.Zero);

    private static StudySettings Settings(bool enabled, string time)
    {
        var clock = new FixedTime(Now);
        var settings = StudySettings.Defaults(Guid.NewGuid(), clock);
        Assert.True(settings.Update(enabled, TimeOnly.Parse(time), 10, 100, clock).IsSuccess);
        return settings;
    }

    [Fact]
    public void The_slot_is_due_after_its_time_within_the_grace_and_only_once()
    {
        var settings = Settings(true, "08:00");
        var slot = settings.DueReminder(Now, SaoPaulo);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 11, 0, 0, TimeSpan.Zero), slot);

        settings.MarkReminded(slot!.Value);
        Assert.Null(settings.DueReminder(Now, SaoPaulo));
        Assert.NotNull(settings.DueReminder(Now.AddDays(1), SaoPaulo));
    }

    [Theory]
    [InlineData(false, "08:00")] // off
    [InlineData(true, "08:30")]  // not yet
    [InlineData(true, "07:30")]  // past the 30-minute grace: the day is skipped
    public void No_slot(bool enabled, string time) => Assert.Null(Settings(enabled, time).DueReminder(Now, SaoPaulo));

    [Fact]
    public void Moving_the_time_later_sends_again_today_and_bad_limits_fail()
    {
        var clock = new FixedTime(Now);
        var settings = Settings(true, "08:00");
        settings.MarkReminded(settings.DueReminder(Now, SaoPaulo)!.Value);

        Assert.True(settings.Update(true, new TimeOnly(8, 5), 10, 100, clock).IsSuccess);
        Assert.NotNull(settings.DueReminder(Now, SaoPaulo));
        Assert.True(settings.Update(true, new TimeOnly(8, 5), -1, 100, clock).IsFailure);
        Assert.True(settings.Update(true, new TimeOnly(8, 5), 10, 10_001, clock).IsFailure);
    }
}
