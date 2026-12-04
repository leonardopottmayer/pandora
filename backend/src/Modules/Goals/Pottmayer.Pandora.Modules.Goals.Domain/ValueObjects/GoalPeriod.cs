using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

/// <summary>The period a recurring goal starts over in.</summary>
public sealed record GoalPeriod : IDomainValue<GoalPeriod>
{
    public string Value { get; }

    private GoalPeriod(string value) => Value = value;

    public static readonly GoalPeriod Day = new("day");
    public static readonly GoalPeriod Week = new("week");
    public static readonly GoalPeriod Month = new("month");
    public static readonly GoalPeriod Quarter = new("quarter");
    public static readonly GoalPeriod Year = new("year");

    public static readonly IReadOnlyList<GoalPeriod> All = [Day, Week, Month, Quarter, Year];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static GoalPeriod FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported goal period value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
