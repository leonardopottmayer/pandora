using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Cards;

/// <summary>No suggestion: the user sees the answer and rates themselves.</summary>
public sealed class SelfGrader : IAnswerGrader
{
    public const string GraderKey = "self";
    public string Key => GraderKey;

    public Task<Result<GradeSuggestion>> GradeAsync(GradeRequest request, CancellationToken ct = default) =>
        Task.FromResult(Result<GradeSuggestion>.Success(GradeSuggestion.None));
}

/// <summary>
/// The chosen options, or the typed text with case, accents and spaces ignored. Right is good, wrong is
/// again; a kind it cannot compare gets no suggestion.
/// </summary>
public sealed class ExactGrader : IAnswerGrader
{
    public const string GraderKey = "exact";
    public string Key => GraderKey;

    public Task<Result<GradeSuggestion>> GradeAsync(GradeRequest request, CancellationToken ct = default)
    {
        bool? right = request.CardKind switch
        {
            "multiple-choice" => ChoicesMatch(request.Content, request.Answer),
            "short-answer" => TextMatches(request.Content, request.Answer),
            _ => null,
        };
        var suggestion = right is null ? GradeSuggestion.None : new GradeSuggestion(right.Value ? Rating.Good : Rating.Again, null);
        return Task.FromResult(Result<GradeSuggestion>.Success(suggestion));
    }

    /// <summary>The answer is the chosen option indexes, comma-separated ("0,2").</summary>
    private static bool ChoicesMatch(JsonObject content, string? answer)
    {
        var correct = MultipleChoiceCardKind.Correct(content) ?? [];
        var chosen = (answer ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var i) ? i : -1)
            .ToHashSet();
        return chosen.SetEquals(correct);
    }

    private static bool TextMatches(JsonObject content, string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer)) return false;
        var given = Normalize(answer);
        IEnumerable<string> accepted = [content["answer"]!.GetValue<string>(), .. CardContent.Texts(content, "accept") ?? []];
        return accepted.Any(a => Normalize(a) == given);
    }

    public static string Normalize(string text)
    {
        var builder = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(char.ToLowerInvariant(c));
        return string.Join(' ', builder.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
