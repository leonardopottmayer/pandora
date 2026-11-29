using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Interpret;

/// <summary>
/// How a reply is spoken: the voice (the user's pick, or a default for the persona's gender), a style
/// instruction built from the persona so the tone reaches the intonation, and the text with the markup a
/// voice would read aloud taken out.
/// </summary>
public static partial class AssistantSpeech
{
    /// <summary>The longest text spoken at once: a few paragraphs, so a long list does not become minutes of audio.</summary>
    public const int MaxTextLength = 1500;

    public static string Voice(AssistantProfile profile) =>
        profile.VoiceName ?? (profile.PersonaGender == PersonaGender.Masculine ? "Charon" : "Kore");

    public static string Style(AssistantProfile profile, string locale)
    {
        var parts = new List<string>
        {
            locale.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ? "Say in Brazilian Portuguese" : "Say",
            profile.PersonaStyle == PersonaStyle.Sarcastic ? "with dry, deadpan sarcasm"
            : profile.PersonaStyle == PersonaStyle.Witty ? "playfully, with a smile in the voice"
            : profile.PersonaStyle == PersonaStyle.Buddy ? "relaxed and warm, like a close friend"
            : profile.PersonaStyle == PersonaStyle.Butler ? "politely and formally, with understated irony"
            : "in a clear, friendly tone",
        };
        if (profile.SpeechRegister == SpeechRegister.Casual)
            parts.Add("at a relaxed, conversational pace");
        if (profile.PersonaAge is { } age)
            parts.Add($"sounding about {age} years old");
        return string.Join(", ", parts);
    }

    /// <summary>The reply without markdown (bold, headings, code marks), capped at <see cref="MaxTextLength"/>.</summary>
    public static string Clean(string text)
    {
        var plain = Markup().Replace(text, "").Trim();
        return plain.Length <= MaxTextLength ? plain : plain[..MaxTextLength];
    }

    [GeneratedRegex(@"\*\*|__|`|^#+\s*", RegexOptions.Multiline)]
    private static partial Regex Markup();
}
