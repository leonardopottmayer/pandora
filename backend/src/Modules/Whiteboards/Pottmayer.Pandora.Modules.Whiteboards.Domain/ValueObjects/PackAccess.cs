using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

/// <summary>Who sees a pack: every user (free) or only users with a grant (granted).</summary>
public sealed record PackAccess : IDomainValue<PackAccess>
{
    public string Value { get; }

    private PackAccess(string value) => Value = value;

    public static readonly PackAccess Free = new("free");
    public static readonly PackAccess Granted = new("granted");

    public static readonly IReadOnlyList<PackAccess> All = [Free, Granted];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static PackAccess FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported pack access value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
