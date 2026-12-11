using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

/// <summary>A dashboard's name and the shape and layout of its widgets.</summary>
public sealed class DashboardTests
{
    private static readonly JsonElement Empty = JsonSerializer.Deserialize<JsonElement>("{}");

    private static DashboardWidget Widget(int x = 0, int w = 6, int y = 0, int h = 3, string kind = DashboardWidget.Velocity, string? title = null) =>
        new(Guid.Empty, kind, title, x, y, w, h, Empty);

    private static Result Create(params DashboardWidget[] widgets) =>
        new(Dashboard.Create(Guid.NewGuid(), Guid.NewGuid(), " Sprint ", false, widgets, TimeProvider.System));

    private sealed record Result(Pottmayer.Tars.Core.Primitives.Outcomes.Result<Dashboard> Inner)
    {
        public string? Code => Inner.IsFailure ? Inner.Errors[0].Code : null;
    }

    [Fact]
    public void Keeps_valid_widgets_with_new_ids_and_a_trimmed_name()
    {
        var dashboard = Create(Widget(), Widget(x: 6, title: "  Velocity  ")).Inner.Value!;

        Assert.Equal("Sprint", dashboard.Name);
        var widgets = dashboard.ReadWidgets();
        Assert.All(widgets, w => Assert.NotEqual(Guid.Empty, w.Id));
        Assert.Equal("Velocity", widgets[1].Title);
    }

    [Theory]
    [InlineData(-1, 6, 0, 3)]
    [InlineData(7, 6, 0, 3)]
    [InlineData(0, 13, 0, 3)]
    [InlineData(0, 6, -1, 3)]
    [InlineData(0, 6, 0, 9)]
    public void Refuses_a_widget_off_the_grid(int x, int w, int y, int h) =>
        Assert.Equal("Dashboards.InvalidWidget", Create(Widget(x, w, y, h)).Code);

    [Fact]
    public void Refuses_unknown_kinds_too_many_widgets_and_bad_names()
    {
        Assert.Equal("Dashboards.InvalidWidget", Create(Widget(kind: "radar")).Code);
        Assert.Equal(DashboardErrors.TooManyWidgets.Code, Create([.. Enumerable.Range(0, 31).Select(i => Widget(y: i))]).Code);
        Assert.Equal(DashboardErrors.InvalidName.Code,
            Dashboard.Create(Guid.NewGuid(), Guid.NewGuid(), " ", false, [], TimeProvider.System).Errors[0].Code);
    }

    [Fact]
    public void A_duplicate_is_personal_with_new_widget_ids()
    {
        var source = Dashboard.Create(Guid.NewGuid(), Guid.NewGuid(), "Team", true, [Widget()], TimeProvider.System).Value!;
        var copy = source.Duplicate(Guid.NewGuid(), "Team (copy)", TimeProvider.System).Value!;

        Assert.False(copy.IsShared);
        Assert.NotEqual(source.ReadWidgets()[0].Id, copy.ReadWidgets()[0].Id);
    }
}
