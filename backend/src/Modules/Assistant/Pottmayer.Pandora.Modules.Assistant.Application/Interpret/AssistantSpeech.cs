using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Interpret;

/// <summary>
/// How a reply is spoken: the voice (the user's pick, or a default for the persona's gender), the language
/// (the account's), director's notes built from the persona so the tone reaches the intonation, and the text
/// with the markup a voice would read aloud taken out.
/// </summary>
public static partial class AssistantSpeech
{
    /// <summary>The longest text spoken at once: a few paragraphs, so a long list does not become minutes of audio.</summary>
    public const int MaxTextLength = 1500;

    public static string Voice(AssistantProfile profile) =>
        profile.VoiceName ?? (profile.PersonaGender == PersonaGender.Masculine ? "Charon" : "Kore");

    /// <summary>The speech language for an account language: "pt-BR", or "en-US" for English.</summary>
    public static string Language(string locale) =>
        locale.StartsWith("pt", StringComparison.OrdinalIgnoreCase) ? "pt-BR"
        : locale.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "en-US"
        : locale;

    /// <summary>
    /// The director's notes, one aspect per line. Portuguese asks for a native accent too: without it the
    /// voices sounded foreign.
    /// </summary>
    public static string Style(AssistantProfile profile, string language)
    {
        var lines = new List<string>();
        if (language == "pt-BR")
            lines.Add("Accent: native Brazilian Portuguese, with natural Brazilian pronunciation and rhythm.");
        lines.Add("Style: " + (profile.PersonaStyle == PersonaStyle.Sarcastic ? "dry, deadpan sarcasm."
            : profile.PersonaStyle == PersonaStyle.Witty ? "playful, with a smile in the voice."
            : profile.PersonaStyle == PersonaStyle.Buddy ? "relaxed and warm, like a close friend."
            : profile.PersonaStyle == PersonaStyle.Butler ? "polite and formal, with understated irony."
            : "clear and friendly."));
        if (profile.SpeechRegister == SpeechRegister.Casual)
            lines.Add("Pace: relaxed, conversational.");
        if (profile.PersonaAge is { } age)
            lines.Add($"Age: sounds about {age} years old.");
        return string.Join('\n', lines);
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
