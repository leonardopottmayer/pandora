using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

/// <summary>When a spoken reply plays: after every reply, or only after the user spoke.</summary>
public sealed class VoiceReply : IDomainValue<VoiceReply>
{
    public static readonly VoiceReply Always = new("always");

    /// <summary>Only when the user sent a voice note. The default.</summary>
    public static readonly VoiceReply WhenSpoken = new("when-spoken");

    public string Value { get; }

    private VoiceReply(string value) => Value = value;

    public static VoiceReply FromValue(string value) => value switch
    {
        "always" => Always,
        "when-spoken" => WhenSpoken,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown voice reply.")
    };

    public override string ToString() => Value;
}
