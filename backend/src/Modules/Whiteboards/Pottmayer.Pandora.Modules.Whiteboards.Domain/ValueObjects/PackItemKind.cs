using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

/// <summary>What a pack item is: an icon, a shape or a template.</summary>
public sealed record PackItemKind : IDomainValue<PackItemKind>
{
    public string Value { get; }

    private PackItemKind(string value) => Value = value;

    public static readonly PackItemKind Icon = new("icon");
    public static readonly PackItemKind Shape = new("shape");
    public static readonly PackItemKind Template = new("template");

    public static readonly IReadOnlyList<PackItemKind> All = [Icon, Shape, Template];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static PackItemKind FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported pack item kind value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
