using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

/// <summary>Whether a goal starts over every period or runs to a deadline (GO-1).</summary>
public sealed record GoalShape : IDomainValue<GoalShape>
{
    public string Value { get; }

    private GoalShape(string value) => Value = value;

    public static readonly GoalShape Recurring = new("recurring");
    public static readonly GoalShape Deadline = new("deadline");

    public static readonly IReadOnlyList<GoalShape> All = [Recurring, Deadline];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static GoalShape FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported goal shape value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
