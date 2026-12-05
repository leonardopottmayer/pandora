using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

/// <summary>How a goal's value is judged against its target.</summary>
public sealed record GoalRule : IDomainValue<GoalRule>
{
    public string Value { get; }

    private GoalRule(string value) => Value = value;

    public static readonly GoalRule AtLeast = new("at-least");
    public static readonly GoalRule AtMost = new("at-most");
    public static readonly GoalRule Between = new("between");
    public static readonly GoalRule Reach = new("reach");

    public static readonly IReadOnlyList<GoalRule> All = [AtLeast, AtMost, Between, Reach];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static GoalRule FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported goal rule value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
