using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Services;
using Xunit;
using Period = Pottmayer.Pandora.Modules.Career.Domain.Services.TechnologyTime.Period;

namespace Pottmayer.Pandora.Modules.Career.Tests;

public sealed class TechnologyTimeTests
{
    private static readonly DateOnly Today = new(2026, 12, 19);
    private static DateOnly D(int y, int m, int d) => new(y, m, d);

    [Fact]
    public void A_year_long_position_is_twelve_months() =>
        Assert.Equal(12, TechnologyTime.Months([new Period(D(2020, 1, 1), D(2020, 12, 31))], Today));

    [Fact]
    public void Overlapping_periods_count_once() =>
        Assert.Equal(12, TechnologyTime.Months(
            [new Period(D(2020, 1, 1), D(2020, 8, 31)), new Period(D(2020, 6, 1), D(2020, 12, 31))], Today));

    [Fact]
    public void Back_to_back_periods_join_and_a_gap_is_left_out() =>
        Assert.Equal(6, TechnologyTime.Months(
            [new Period(D(2020, 1, 1), D(2020, 3, 31)), new Period(D(2020, 4, 1), D(2020, 4, 30)),
             new Period(D(2021, 1, 1), D(2021, 2, 28))], Today));

    [Fact]
    public void An_open_end_runs_to_today_and_the_future_counts_nothing()
    {
        Assert.Equal(12, TechnologyTime.Months([new Period(D(2025, 12, 20), null)], Today));
        Assert.Equal(0, TechnologyTime.Months([new Period(D(2027, 1, 1), null)], Today));
        Assert.Equal(12, TechnologyTime.Months([new Period(D(2025, 12, 20), D(2030, 1, 1))], Today));
    }

    [Fact]
    public void Nothing_linked_is_zero() => Assert.Equal(0, TechnologyTime.Months([], Today));

    [Fact]
    public void A_project_takes_each_missing_date_from_its_position()
    {
        var time = TimeProvider.System;
        var position = Position.Create(Guid.NewGuid(), new PositionFields(
            Guid.NewGuid(), "Dev", "clt", null, D(2020, 1, 1), D(2022, 6, 30), null, null), time).Value!;

        Assert.Equal(new Period(D(2020, 1, 1), D(2022, 6, 30)), TechnologyTime.Of(Project(null, null), position));
        Assert.Equal(new Period(D(2021, 3, 1), D(2022, 6, 30)), TechnologyTime.Of(Project(D(2021, 3, 1), null), position));
        // A personal project without a start has no period.
        Assert.Null(TechnologyTime.Of(Project(null, null), null));
        Assert.Equal(new Period(D(2024, 1, 1), null), TechnologyTime.Of(Project(D(2024, 1, 1), null), null));

        Project Project(DateOnly? start, DateOnly? end) => Domain.Aggregates.Project.Create(Guid.NewGuid(), new ProjectFields(
            null, "P", null, null, null, null, start, end, null, null, null), time).Value!;
    }
}
