using Pottmayer.Pandora.Modules.Assistant.Application.Interpret;
using Xunit;

namespace Pottmayer.Pandora.Modules.Assistant.Tests;

public sealed class AssistantBudgetTests
{
    [Fact]
    public void The_month_follows_the_users_zone_and_starts_in_utc()
    {
        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

        // 01:00 UTC on Dec 1st is still Nov 30th, 22:00 in São Paulo.
        var (month, start) = AssistantBudget.MonthOf(new DateTimeOffset(2026, 12, 1, 1, 0, 0, TimeSpan.Zero), saoPaulo);

        Assert.Equal("2026-11", month);
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 3, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(TimeSpan.Zero, start.Offset);
    }
}
