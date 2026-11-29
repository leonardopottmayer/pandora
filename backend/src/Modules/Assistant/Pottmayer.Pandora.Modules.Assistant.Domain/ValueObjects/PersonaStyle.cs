using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

/// <summary>
/// How the assistant talks in what the model writes. It sets the tone only: the rules, confirmations and
/// facts are the same in every style.
/// </summary>
public sealed class PersonaStyle : IDomainValue<PersonaStyle>
{
    /// <summary>Clear, friendly and to the point. The default.</summary>
    public static readonly PersonaStyle Plain = new("plain");

    /// <summary>Light and playful, with a quip now and then.</summary>
    public static readonly PersonaStyle Witty = new("witty");

    /// <summary>Polite, formal and dry, with understated irony.</summary>
    public static readonly PersonaStyle Butler = new("butler");

    public string Value { get; }

    private PersonaStyle(string value) => Value = value;

    public static PersonaStyle FromValue(string value) => value switch
    {
        "plain" => Plain,
        "witty" => Witty,
        "butler" => Butler,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown persona style.")
    };

    public override string ToString() => Value;
}
