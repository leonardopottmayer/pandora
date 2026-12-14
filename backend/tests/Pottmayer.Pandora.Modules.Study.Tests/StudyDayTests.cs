using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Xunit;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class StudyDayTests
{
    private sealed class Zone(string id) : IEffectiveTimeZoneResolver
    {
        public Task<TimeZoneInfo> ResolveAsync(Guid userId, string? requested = null, CancellationToken ct = default) =>
            Task.FromResult(ResolveDefault());

        public TimeZoneInfo ResolveDefault() => TimeZoneInfo.FindSystemTimeZoneById(id);
    }

    [Fact]
    public async Task The_day_is_the_users_midnight_to_midnight_in_utc()
    {
        // 01:30 UTC on the 14th is still the 13th in São Paulo (UTC−3).
        var day = await StudyDay.ResolveAsync(new Zone("America/Sao_Paulo"), Guid.NewGuid(),
            new FixedTime(new DateTimeOffset(2026, 12, 14, 1, 30, 0, TimeSpan.Zero)), CancellationToken.None);

        // PostgreSQL only takes UTC offsets for timestamptz.
        Assert.Equal(TimeSpan.Zero, day.Start.Offset);
        Assert.Equal(TimeSpan.Zero, day.End.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 3, 0, 0, TimeSpan.Zero), day.Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 3, 0, 0, TimeSpan.Zero), day.End);
        Assert.Equal(new DateOnly(2026, 12, 13), day.DateOf(day.Now));
    }
}
