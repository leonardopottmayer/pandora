using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Goals.Tests;

public sealed class GoalTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);
    private static readonly TimeProvider Clock = TimeProvider.System;

    private static GoalSettings Settings(string name = "Água", DateOnly? deadline = null, short weekdays = Goal.EveryDay) =>
        new(name, "L", "#1677ff", "drop", weekdays, true, GoalDisplay.Ring, deadline);

    private static Goal Water(decimal target = 3) =>
        Goal.Create(Guid.NewGuid(), GoalKind.Quantity, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Day, Settings(), target, null, Today, Clock).Value!;

    [Fact]
    public void Create_starts_with_one_target_on_today()
    {
        var goal = Water();

        var target = Assert.Single(goal.Targets);
        Assert.Equal(Today, target.StartsOn);
        Assert.Equal(3, target.Target);
    }

    [Theory]
    [InlineData("recurring", null, "at-least")]   // GO-1: a recurring goal needs a period
    [InlineData("recurring", "day", "reach")]     // and cannot use reach
    [InlineData("deadline", "day", "reach")]      // a deadline goal has no period
    [InlineData("deadline", null, "at-least")]    // and only reach
    public void Create_rejects_mixed_shapes(string shape, string? period, string rule)
    {
        var deadline = shape == "deadline" ? Today.AddMonths(6) : (DateOnly?)null;
        var result = Goal.Create(Guid.NewGuid(), GoalKind.Measured, GoalShape.FromValue(shape), GoalRule.FromValue(rule),
            period is null ? null : GoalPeriod.FromValue(period), Settings(deadline: deadline), 78, null, Today, Clock);

        Assert.True(result.IsFailure);
        Assert.Equal(GoalErrors.InvalidShape.Code, result.Errors.Single().Code);
    }

    [Fact]
    public void Create_rejects_a_deadline_that_is_not_after_the_start()
    {
        var result = Goal.Create(Guid.NewGuid(), GoalKind.Measured, GoalShape.Deadline, GoalRule.Reach, null,
            Settings(deadline: Today), 78, null, Today, Clock);

        Assert.Equal(GoalErrors.InvalidDeadline.Code, result.Errors.Single().Code);
    }

    [Theory]
    [InlineData("between", 7, null)]     // between needs a max
    [InlineData("between", 9, 7.0)]      // above the min
    [InlineData("at-least", 3, 5.0)]     // and only between takes one
    [InlineData("at-least", 0, null)]
    public void Create_rejects_invalid_targets(string rule, decimal target, double? max)
    {
        var result = Goal.Create(Guid.NewGuid(), GoalKind.Duration, GoalShape.Recurring, GoalRule.FromValue(rule), GoalPeriod.Day,
            Settings(), target, (decimal?)max, Today, Clock);

        Assert.Equal(GoalErrors.InvalidTarget.Code, result.Errors.Single().Code);
    }

    [Fact]
    public void A_daily_check_targets_exactly_one()
    {
        var result = Goal.Create(Guid.NewGuid(), GoalKind.Check, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Day,
            Settings(), 2, null, Today, Clock);

        Assert.Equal(GoalErrors.InvalidTarget.Code, result.Errors.Single().Code);
    }

    [Fact]
    public void Units_and_weekdays_only_stay_where_they_mean_something()
    {
        var weekly = Goal.Create(Guid.NewGuid(), GoalKind.Duration, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Week,
            Settings(weekdays: 31), 300, null, Today, Clock).Value!;

        Assert.Null(weekly.Unit);
        Assert.Equal(Goal.EveryDay, weekly.Weekdays);
    }

    [Fact]
    public void Update_keeps_past_targets_and_starts_the_new_one_on_the_given_day()
    {
        var goal = Water();
        var monday = Today.AddDays(7);

        Assert.Null(goal.Update(Settings(), 2.5m, null, monday, Clock));

        Assert.Equal([(Today, 3m), (monday, 2.5m)], goal.Targets.Select(t => (t.StartsOn, t.Target)).OrderBy(t => t.Item1));
    }

    [Fact]
    public void Update_on_the_same_day_changes_that_target_instead_of_adding_one()
    {
        var goal = Water();

        goal.Update(Settings(), 2m, null, Today, Clock);
        goal.Update(Settings(), 4m, null, Today.AddDays(-30), Clock); // before the start: the first target

        Assert.Equal(4m, Assert.Single(goal.Targets).Target);
    }

    [Fact]
    public void Update_with_the_same_target_adds_nothing()
    {
        var goal = Water();

        goal.Update(Settings("Beber água"), 3m, null, Today.AddDays(5), Clock);

        Assert.Single(goal.Targets);
        Assert.Equal("Beber água", goal.Name);
    }

    [Fact]
    public void A_failed_update_leaves_the_goal_as_it_was()
    {
        var goal = Water();

        var error = goal.Update(Settings(name: ""), 3m, null, Today, Clock);

        Assert.Equal(GoalErrors.InvalidName.Code, error!.Code);
        Assert.Equal("Água", goal.Name);
    }

    [Theory]
    [InlineData("check", null, 1.0)]
    [InlineData("check", 7.0, 1.0)]
    [InlineData("scale", 4.0, 4.0)]
    [InlineData("scale", 6.0, null)]
    [InlineData("scale", 3.5, null)]
    [InlineData("quantity", 0.25, 0.25)]
    [InlineData("quantity", 0.0, null)]
    [InlineData("quantity", null, null)]
    public void EntryValue_follows_the_kind(string kind, double? value, double? expected)
    {
        var goal = Goal.Create(Guid.NewGuid(), GoalKind.FromValue(kind), GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Week,
            Settings(), kind == "scale" ? 4 : 3, null, Today, Clock).Value!;

        Assert.Equal((decimal?)expected, goal.EntryValue((decimal?)value));
    }

    [Theory]
    [InlineData("budget", "quantity", "recurring", "at-most", "month", true, "BRL", true)]
    [InlineData("budget", "quantity", "recurring", "at-least", "month", true, "BRL", false)] // GO-10: a budget is an at-most
    [InlineData("budget", "quantity", "recurring", "at-most", "week", true, "BRL", false)]   // and monthly
    [InlineData("budget", "quantity", "recurring", "at-most", "month", false, "BRL", false)] // and needs its category
    [InlineData("contributions", "quantity", "recurring", "at-least", "week", false, "USD", true)]
    [InlineData("contributions", "quantity", "deadline", "reach", null, false, "BRL", true)]
    [InlineData("contributions", "quantity", "recurring", "at-least", "month", false, null, false)] // needs a currency
    [InlineData("balance", "value", "deadline", "reach", null, true, "BRL", true)]
    [InlineData("balance", "quantity", "deadline", "reach", null, true, "BRL", false)]
    [InlineData("manual", "quantity", "recurring", "at-least", "day", false, "BRL", false)] // a manual goal has no currency
    public void A_source_fits_only_its_shape(string source, string kind, string shape, string rule, string? period, bool withRef, string? currency, bool fits)
    {
        var link = new GoalSourceLink(GoalSource.FromValue(source), withRef ? Guid.NewGuid() : null, currency);

        Assert.Equal(fits, link.Fits(GoalKind.FromValue(kind), GoalShape.FromValue(shape), GoalRule.FromValue(rule),
            period is null ? null : GoalPeriod.FromValue(period)));
    }

    [Fact]
    public void A_budget_goal_keeps_no_target_and_no_weekdays()
    {
        var link = new GoalSourceLink(GoalSource.Budget, Guid.NewGuid(), "BRL");
        var goal = Goal.Create(Guid.NewGuid(), GoalKind.Quantity, GoalShape.Recurring, GoalRule.AtMost, GoalPeriod.Month,
            Settings(weekdays: 31), 0, null, Today, Clock, link).Value!;

        Assert.Empty(goal.Targets);
        Assert.Null(goal.Unit);
        Assert.Equal(Goal.EveryDay, goal.Weekdays);
        Assert.Null(goal.Update(Settings("Mercado"), 0, null, Today, Clock));
        Assert.Empty(goal.Targets);
        Assert.Equal("Mercado", goal.Name);
    }
}
