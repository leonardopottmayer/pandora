using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

/// <summary>What a goal measures, and so how its entries add up in a period (sum, days, last value, average).</summary>
public sealed record GoalKind : IDomainValue<GoalKind>
{
    public string Value { get; }

    private GoalKind(string value) => Value = value;

    public static readonly GoalKind Quantity = new("quantity");
    public static readonly GoalKind Duration = new("duration");
    public static readonly GoalKind Check = new("check");
    /// <summary>A measured value (weight, %): the last entry counts. Not named Value, which is the record's string.</summary>
    public static readonly GoalKind Measured = new("value");
    public static readonly GoalKind Scale = new("scale");

    public static readonly IReadOnlyList<GoalKind> All = [Quantity, Duration, Check, Measured, Scale];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static GoalKind FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported goal kind value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
