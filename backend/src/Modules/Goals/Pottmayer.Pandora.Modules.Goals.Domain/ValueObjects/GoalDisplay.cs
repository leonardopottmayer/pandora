using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

/// <summary>How the goal's card shows it on the Today panel.</summary>
public sealed record GoalDisplay : IDomainValue<GoalDisplay>
{
    public string Value { get; }

    private GoalDisplay(string value) => Value = value;

    public static readonly GoalDisplay Ring = new("ring");
    public static readonly GoalDisplay Bar = new("bar");
    public static readonly GoalDisplay Number = new("number");
    public static readonly GoalDisplay Streak = new("streak");

    public static readonly IReadOnlyList<GoalDisplay> All = [Ring, Bar, Number, Streak];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static GoalDisplay FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported goal display value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
