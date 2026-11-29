using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

/// <summary>Whether the assistant speaks its replies. Live conversation joins later as its own mode.</summary>
public sealed class VoiceMode : IDomainValue<VoiceMode>
{
    /// <summary>Text only. The default.</summary>
    public static readonly VoiceMode Off = new("off");

    /// <summary>The reply is synthesized and played after it is written.</summary>
    public static readonly VoiceMode Tts = new("tts");

    public string Value { get; }

    private VoiceMode(string value) => Value = value;

    public static VoiceMode FromValue(string value) => value switch
    {
        "off" => Off,
        "tts" => Tts,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown voice mode.")
    };

    public override string ToString() => Value;
}
