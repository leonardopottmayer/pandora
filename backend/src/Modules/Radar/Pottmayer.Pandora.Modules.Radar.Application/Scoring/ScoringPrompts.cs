using System.Text;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Scoring;

/// <summary>A relevance answer for one item of the batch, by its number in the prompt.</summary>
public sealed record RelevanceScore(int N, int Relevance, string? Summary, string? Reason, IReadOnlyList<string> Tags);

/// <param name="Story">The number of a listed story this item joins, if any.</param>
/// <param name="NewStory">The title of a new story this item starts, if it is news not listed.</param>
public sealed record QualityScore(int Quality, string? Reason, int? Story = null, string? NewStory = null);

/// <summary>
/// The two AI calls of §4.2 and §4.3: the prompts and the parsing of their JSON answers. Answers are checked, not
/// trusted: scores clamp to 0–100, unknown item numbers are dropped, texts are cut.
/// </summary>
public static class ScoringPrompts
{
    public const int MaxTags = 5;

    public static string RelevanceInstruction(string language) => $$"""
        You rank news and posts for one person. For each numbered item, say how relevant it is to their interests.
        Use the interest profile and the examples of what they liked and disliked. Be strict: generic or off-topic
        items score low even when well written.
        Answer only with a JSON array, one object per item:
        [{"n": 1, "relevance": 0-100, "summary": "2 or 3 sentences on what the item says", "reason": "one line on the score", "tags": ["up to 5 short topic tags"]}]
        Write summary, reason and tags in {{language}}.
        """;

    public static string RelevanceText(UserRadar radar, IReadOnlyList<string> liked, IReadOnlyList<string> disliked, IReadOnlyList<(Item Item, string? Source)> items)
    {
        var text = new StringBuilder();
        text.AppendLine($"Radar: {radar.Name}");
        text.AppendLine($"Interest profile: {(string.IsNullOrWhiteSpace(radar.InterestProfile) ? "(none; infer from the radar name and the examples)" : radar.InterestProfile)}");
        if (liked.Count > 0) text.AppendLine("Liked: " + string.Join(" | ", liked));
        if (disliked.Count > 0) text.AppendLine("Disliked: " + string.Join(" | ", disliked));
        text.AppendLine();
        for (var i = 0; i < items.Count; i++)
        {
            var (item, source) = items[i];
            text.Append($"{i + 1}. {item.Title}");
            if (source is not null) text.Append($" — {source}");
            if (item.Author is not null) text.Append($" ({item.Author})");
            if (item.Extra.DurationSeconds is { } d) text.Append($" [{d / 60} min video]");
            text.AppendLine();
            if (!string.IsNullOrWhiteSpace(item.Excerpt)) text.AppendLine("   " + item.Excerpt.ReplaceLineEndings(" "));
        }
        return text.ToString();
    }

    public const string QualityInstruction = """
        You judge the quality of one article or video for a reader who hates wasted time. Score 0-100:
        real substance and new information score high; filler, a clickbait title the content does not deliver,
        AI-generated slop, content repeated from elsewhere, or a member-only paywall that hides the text score low.
        Answer only with JSON: {"quality": 0-100, "reason": "one line saying why"}. Write the reason in the language of the instruction that follows.
        """;

    /// <summary>Added to <see cref="QualityInstruction"/> in radars that group stories (§4.4).</summary>
    public const string StoryInstruction = """

        The text also lists the radar's recent news stories as S1, S2... If this item reports the same news as one of
        them, add "story": its number (1 for S1). If it is news not in the list, add "story": "a short neutral title for
        the news", in the item's language. If it is not news (a tutorial, an opinion piece, a review), leave story out.
        """;

    public static string QualityText(Item item, string? source, string content, string language, IReadOnlyList<string>? stories = null)
    {
        var text = $"Language for the reason: {language}\nTitle: {item.Title}\nSource: {source ?? item.Plugin}\nURL: {item.Url}\n";
        if (stories is not null)
            text += "\nRecent stories:\n" + (stories.Count == 0 ? "(none)\n" : string.Concat(stories.Select((s, i) => $"S{i + 1}: {s}\n")));
        return $"{text}\n{content}";
    }

    public static IReadOnlyList<RelevanceScore>? ParseRelevance(string answer, int count)
    {
        try
        {
            using var doc = JsonDocument.Parse(StripFence(answer));
            var array = doc.RootElement.ValueKind == JsonValueKind.Array ? doc.RootElement
                : doc.RootElement.TryGetProperty("items", out var items) ? items : default;
            if (array.ValueKind != JsonValueKind.Array) return null;

            var scores = new Dictionary<int, RelevanceScore>();
            foreach (var e in array.EnumerateArray())
            {
                if (Int(e, "n") is not { } n || n < 1 || n > count || Int(e, "relevance") is not { } relevance) continue;
                var tags = e.TryGetProperty("tags", out var t) && t.ValueKind == JsonValueKind.Array
                    ? t.EnumerateArray().Select(x => x.GetString()?.Trim()).OfType<string>().Where(x => x.Length > 0).Select(x => Cut(x, 40)!).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxTags).ToList()
                    : [];
                scores[n] = new RelevanceScore(n, Math.Clamp(relevance, 0, 100), Cut(Str(e, "summary"), 1000), Cut(Str(e, "reason"), 300), tags);
            }
            return [.. scores.Values];
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    public static QualityScore? ParseQuality(string answer)
    {
        try
        {
            using var doc = JsonDocument.Parse(StripFence(answer));
            var root = doc.RootElement;
            if (Int(root, "quality") is not { } q) return null;
            var story = root.TryGetProperty("story", out var s) ? s : default;
            return new QualityScore(
                Math.Clamp(q, 0, 100), Cut(Str(root, "reason"), 300),
                story.ValueKind == JsonValueKind.Number && story.TryGetInt32(out var n) ? n : null,
                story.ValueKind == JsonValueKind.String && story.GetString()?.Trim() is { Length: > 0 } title ? Cut(title, Story.TitleMaxLength) : null);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static int? Int(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v)
            ? v.ValueKind == JsonValueKind.Number ? (int)Math.Round(v.GetDouble()) : int.TryParse(v.GetString(), out var i) ? i : null
            : null;

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;

    private static string? Cut(string? s, int max) => s is null || s.Length <= max ? s : s[..max];

    private static string StripFence(string answer)
    {
        var text = answer.Trim();
        if (!text.StartsWith("```", StringComparison.Ordinal)) return text;
        var start = text.IndexOf('\n');
        var end = text.LastIndexOf("```", StringComparison.Ordinal);
        return start >= 0 && end > start ? text[(start + 1)..end] : text;
    }
}
