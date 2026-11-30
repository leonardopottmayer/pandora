using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

/// <summary>How the assistant speaks of itself in gendered languages ("estou pronta"), and the voice it gets.</summary>
public sealed class PersonaGender : IDomainValue<PersonaGender>
{
    /// <summary>The default, matching the factory name "Pandora".</summary>
    public static readonly PersonaGender Feminine = new("feminine");

    public static readonly PersonaGender Masculine = new("masculine");

    public string Value { get; }

    private PersonaGender(string value) => Value = value;

    public static PersonaGender FromValue(string value) => value switch
    {
        "feminine" => Feminine,
        "masculine" => Masculine,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown persona gender.")
    };

    public override string ToString() => Value;
}
