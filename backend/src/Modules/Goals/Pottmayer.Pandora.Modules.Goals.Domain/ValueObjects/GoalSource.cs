using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

/// <summary>Where a goal's number comes from: the user's entries or a Finances figure (GO-10).</summary>
public sealed record GoalSource : IDomainValue<GoalSource>
{
    public string Value { get; }

    private GoalSource(string value) => Value = value;

    public static readonly GoalSource Manual = new("manual");
    public static readonly GoalSource Budget = new("budget");
    public static readonly GoalSource Contributions = new("contributions");
    public static readonly GoalSource Balance = new("balance");

    public static readonly IReadOnlyList<GoalSource> All = [Manual, Budget, Contributions, Balance];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static GoalSource FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported goal source value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
