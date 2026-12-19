using System.Text;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Imports;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Application.Achievements;

/// <summary>What the AI sees when it writes an achievement (spec §8): never a salary, only the work.</summary>
public sealed record AchievementContext(
    string? Company, string? Position, Project? Project, IReadOnlyList<LogEntry> LogEntries, string? Notes);

/// <summary>The prompt of "Write with AI" and how its answer turns into a proposal.</summary>
public static class AchievementWriting
{
    public static string Instruction(string format, string language) => $$"""
        You help a professional turn notes about their work into one resume achievement.
        Write in {{(language == "en" ? "English" : "Brazilian Portuguese")}}.
        Format: {{format switch
        {
            AchievementFormats.Star => "STAR: situation (the context), task (what was asked), action (what the person did), result (what changed).",
            AchievementFormats.Xyz => "XYZ: \"accomplished [X] as measured by [Y], by doing [Z]\" — result is X, metric is Y, action is Z.",
            _ => "free: only the finished text.",
        }}}
        Answer with JSON only, no prose and no code fence:
        { "title": "...", "situation": null, "task": null, "action": null, "result": null, "metric": null,
          "text": "...", "missing": ["..."] }
        Rules:
        - text is the finished resume bullet: one or two lines, starting with a strong past-tense action verb, with the
          number when there is one.
        - title is a short name for the achievement (up to 8 words).
        - Use only facts from the notes. Never invent a number, a percentage or a result. When the result has no number,
          metric is null and missing asks for it (for example "Which number shows the result?").
        - missing lists short questions about what would make the achievement stronger; empty when nothing is missing.
        - Fields the format does not use are null.
        """;

    /// <summary>The notes sent with the instruction: the position, the project's fields, the log entries and the user's notes.</summary>
    public static string Context(AchievementContext c)
    {
        var text = new StringBuilder();
        if (c.Position is not null) text.AppendLine($"Position: {c.Position}{(c.Company is null ? "" : $" at {c.Company}")}");
        if (c.Project is { } p)
        {
            text.AppendLine($"Project: {p.Name}");
            foreach (var (label, value) in new[] { ("Business problem", p.Context), ("Role", p.Role), ("Summary", p.Summary), ("Impact", p.Impact) })
                if (value is not null) text.AppendLine($"{label}: {value}");
        }
        if (c.LogEntries.Count > 0)
        {
            text.AppendLine("Log entries:");
            foreach (var e in c.LogEntries.OrderBy(e => e.OccurredOn)) text.AppendLine($"- {e.OccurredOn:yyyy-MM-dd} ({e.Kind}): {e.Text}");
        }
        if (c.Notes is not null) text.AppendLine($"Notes from the user: {c.Notes}");
        return text.ToString();
    }

    /// <summary>The proposal in an AI answer, or null when it is not the JSON asked for (no title or text).</summary>
    public static AchievementProposalDto? Parse(string answer, string format)
    {
        try
        {
            using var document = JsonDocument.Parse(ImportReading.StripFence(answer));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            string? Field(string name, int max) =>
                root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && Text.Optional(v.GetString()) is { } s
                    ? s[..Math.Min(s.Length, max)] : null;

            var title = Field("title", 200);
            var text = Field("text", Achievement.TextMaxLength);
            if (title is null || text is null) return null;
            var star = format == AchievementFormats.Star;
            var xyz = format == AchievementFormats.Xyz;
            List<string> missing = root.TryGetProperty("missing", out var m) && m.ValueKind == JsonValueKind.Array
                ? [.. m.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(x => x.Length > 0).Take(5)]
                : [];
            return new AchievementProposalDto(title,
                star ? Field("situation", Achievement.TextMaxLength) : null,
                star ? Field("task", Achievement.TextMaxLength) : null,
                star || xyz ? Field("action", Achievement.TextMaxLength) : null,
                star || xyz ? Field("result", Achievement.TextMaxLength) : null,
                Field("metric", 200), text, missing);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
