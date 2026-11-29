using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

/// <summary>How formally the assistant writes: from full, polite sentences to the way a person chats.</summary>
public sealed class SpeechRegister : IDomainValue<SpeechRegister>
{
    public static readonly SpeechRegister Formal = new("formal");

    /// <summary>Natural and correct, not stiff. The default.</summary>
    public static readonly SpeechRegister Standard = new("standard");

    /// <summary>Like a person in a chat: contractions, colloquial forms, short and broken sentences.</summary>
    public static readonly SpeechRegister Casual = new("casual");

    public string Value { get; }

    private SpeechRegister(string value) => Value = value;

    public static SpeechRegister FromValue(string value) => value switch
    {
        "formal" => Formal,
        "standard" => Standard,
        "casual" => Casual,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown speech register.")
    };

    public override string ToString() => Value;
}
