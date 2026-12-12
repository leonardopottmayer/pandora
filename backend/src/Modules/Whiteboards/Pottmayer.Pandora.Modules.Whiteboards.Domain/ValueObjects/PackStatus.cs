using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

/// <summary>A retired pack takes no new items on boards; what is already drawn keeps showing.</summary>
public sealed record PackStatus : IDomainValue<PackStatus>
{
    public string Value { get; }

    private PackStatus(string value) => Value = value;

    public static readonly PackStatus Active = new("active");
    public static readonly PackStatus Retired = new("retired");

    public static readonly IReadOnlyList<PackStatus> All = [Active, Retired];

    public static PackStatus FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported pack status value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
