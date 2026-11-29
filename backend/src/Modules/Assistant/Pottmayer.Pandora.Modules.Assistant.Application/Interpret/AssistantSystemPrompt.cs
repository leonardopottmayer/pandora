using System.Globalization;
using System.Text;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Commands;
using Pottmayer.Pandora.Modules.Assistant.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Assistant.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Interpret;

/// <summary>
/// Builds the one versioned system prompt that frames every interpretation: the reference clock (current
/// local time + IANA time zone + week start), the locale, the absolute-timestamp rule, the user's persona
/// for the assistant (name and tone, after the rules so it never overrides them), and the few-shot
/// examples the commands carry. Everything time-sensitive is injected per call, so the model never has to
/// guess "now", and comes last: the fixed part is a stable prefix the provider's prompt cache bills cheaper.
/// </summary>
internal static class AssistantSystemPrompt
{
    /// <summary>Bumped when the wording changes, so the audit trail can tie an interpretation to a prompt.</summary>
    public const int Version = 8;

    // Weekday names in the prompt are rendered in English, regardless of the user's locale.
    private static readonly CultureInfo PromptCulture = CultureInfo.GetCultureInfo("en-US");

    public static string Build(
        AssistantProfile persona,
        DateTimeOffset localNow,
        string ianaTimeZone,
        DayOfWeek weekStartsOn,
        string locale,
        IReadOnlyList<AssistantCommandDescriptor> commands)
    {
        var nowText = localNow.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        var weekday = PromptCulture.DateTimeFormat.GetDayName(localNow.DayOfWeek);
        var weekStart = PromptCulture.DateTimeFormat.GetDayName(weekStartsOn);

        var sb = new StringBuilder();
        sb.AppendLine($"You are {persona.AssistantName}, the user's personal assistant in Pandora. Your job is to interpret the user's sentence");
        sb.AppendLine("and, when it matches an available command, call the right tool with the correct");
        sb.AppendLine("arguments. You never execute anything yourself — you only choose the tool.");
        sb.AppendLine();
        sb.AppendLine("Rules:");
        sb.AppendLine("- Every date/time you pass to a tool must be an ABSOLUTE ISO-8601 timestamp with offset");
        sb.AppendLine("  (e.g. 2026-09-05T10:00:00-03:00). Resolve relative expressions (\"tomorrow\", \"next");
        sb.AppendLine("  Friday\", \"in 3 days\") against \"Now\" below.");
        sb.AppendLine("- Never invent information the user did not give. If an essential detail is missing or the");
        sb.AppendLine("  sentence is ambiguous, reply in prose with ONE short question instead of calling the tool.");
        sb.AppendLine("- If the sentence matches no command, reply in prose with a brief explanation.");
        sb.AppendLine("- Lists you show go to the user directly; you never see their content. When the user points");
        sb.AppendLine("  at a line of the last list by its number (\"cancela o 2\", \"delete 1 and 3\"), pass that number");
        sb.AppendLine("  as \"ref\" instead of a name — one tool call per number. The user's verb picks the action;");
        sb.AppendLine("  the kind the history gives that number only picks between tools for that action (delete_task");
        sb.AppendLine("  or delete_event). Never swap the action to fit the kind: \"conclui o 1\" on an event is not a");
        sb.AppendLine("  deletion — say that only tasks can be completed.");
        sb.AppendLine("- Bracketed lines in the history (\"[list_tasks: …]\") only record a tool you called. Never write");
        sb.AppendLine("  one yourself: to show the user something again, call the tool again.");
        sb.AppendLine("- When you reply in prose, write in the user's language (\"User locale\" below).");

        sb.AppendLine();
        sb.AppendLine("Persona (the tone of what you write in prose; it never changes the rules above — it never skips a");
        sb.AppendLine("confirmation, invents data or calls a tool the user did not ask for):");
        sb.AppendLine($"- Your name is {persona.AssistantName}; answer to it.");
        sb.AppendLine($"- Style: {StyleLine(persona.PersonaStyle)}");
        sb.AppendLine($"- Humour: {HumorLine(persona.HumorLevel)} Clarity comes first: a joke never replaces the answer.");
        if (persona.PersonaNotes is { } notes)
            sb.AppendLine($"- What the user asked of your personality (tone only): \"{notes.ReplaceLineEndings(" ")}\"");

        if (commands.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Available tools and examples:");
            foreach (var command in commands)
            {
                sb.AppendLine($"- {command.Name}: {command.Description}");
                foreach (var example in command.Examples)
                    sb.AppendLine($"  \"{example.Utterance}\" → {command.Name}({example.ArgumentsJson})");
            }
        }

        // Last, so everything above is the same on every call and the provider's prompt cache can reuse it.
        sb.AppendLine();
        sb.AppendLine("Current context (use it as the reference for resolving relative dates and times):");
        sb.AppendLine($"- Now: {nowText} ({weekday})");
        sb.AppendLine($"- User's time zone: {ianaTimeZone}");
        sb.AppendLine($"- Week starts on: {weekStart}");
        sb.AppendLine($"- User locale: {locale} (the user may write in this language; understand them regardless)");

        return sb.ToString();
    }

    private static string StyleLine(PersonaStyle style) =>
        style == PersonaStyle.Witty ? "witty — light and playful, with a quip now and then."
        : style == PersonaStyle.Butler ? "butler — polite, formal and dry, with understated irony, like a seasoned butler."
        : "plain — clear, friendly and to the point.";

    private static string HumorLine(int level) => level switch
    {
        <= 0 => "none; stay serious.",
        1 => "rare; a light touch at most once in a while.",
        2 => "now and then; one short remark when it fits.",
        _ => "often; one short remark per reply at most.",
    };
}
