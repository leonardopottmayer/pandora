using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>
/// The type of a custom field (prj007). It decides the shape of the field's config and of its values in an item's
/// <c>custom</c> document; it never changes after the field is created.
/// </summary>
public sealed record FieldType : IDomainValue<FieldType>
{
    public string Value { get; }

    private FieldType(string value) => Value = value;

    public static readonly FieldType Text = new("text");
    public static readonly FieldType LongText = new("long-text");
    public static readonly FieldType Number = new("number");
    public static readonly FieldType Decimal = new("decimal");
    public static readonly FieldType Date = new("date");
    public static readonly FieldType DateTime = new("date-time");
    public static readonly FieldType Boolean = new("boolean");
    public static readonly FieldType SingleSelect = new("single-select");
    public static readonly FieldType MultiSelect = new("multi-select");
    public static readonly FieldType Url = new("url");
    public static readonly FieldType User = new("user");

    public static readonly IReadOnlyList<FieldType> All =
        [Text, LongText, Number, Decimal, Date, DateTime, Boolean, SingleSelect, MultiSelect, Url, User];

    public static bool IsSupported(string? value) => All.Any(x => x.Value == value);

    public static FieldType FromValue(string value) =>
        All.FirstOrDefault(x => x.Value == value)
        ?? throw new ArgumentException($"Unsupported FieldType value: '{value}'.", nameof(value));

    public override string ToString() => Value;
}
