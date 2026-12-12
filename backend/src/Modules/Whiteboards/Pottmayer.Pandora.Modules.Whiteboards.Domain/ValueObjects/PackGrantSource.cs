using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

/// <summary>Where a grant came from: given by an administrator, or bought.</summary>
public sealed record PackGrantSource : IDomainValue<PackGrantSource>
{
    public string Value { get; }

    private PackGrantSource(string value) => Value = value;

    public static readonly PackGrantSource Admin = new("admin");
    public static readonly PackGrantSource Purchase = new("purchase");

    public static readonly IReadOnlyList<PackGrantSource> All = [Admin, Purchase];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static PackGrantSource FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported pack grant source value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
