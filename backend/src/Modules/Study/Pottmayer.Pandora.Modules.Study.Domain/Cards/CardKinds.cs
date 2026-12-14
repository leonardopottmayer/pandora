using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Cards;

/// <summary>{ front, back }: the user recalls, shows the back and rates themselves.</summary>
public sealed class BasicCardKind : ICardKind
{
    public string Key => "basic";
    public string DefaultGrader => SelfGrader.GraderKey;

    public Result Validate(JsonObject content) =>
        CardContent.Text(content, "front") && CardContent.Text(content, "back")
            ? Result.Success()
            : CardContent.Invalid("A basic card needs a front and a back.");

    public JsonObject ForReview(JsonObject content) => new() { ["front"] = content["front"]!.GetValue<string>() };
}

/// <summary>{ question, options[], correct[], explanation? }: correct holds option indexes.</summary>
public sealed class MultipleChoiceCardKind : ICardKind
{
    public const int MaxOptions = 10;

    public string Key => "multiple-choice";
    public string DefaultGrader => ExactGrader.GraderKey;

    public Result Validate(JsonObject content)
    {
        if (!CardContent.Text(content, "question")) return CardContent.Invalid("A multiple-choice card needs a question.");
        var options = CardContent.Texts(content, "options");
        if (options is null || options.Count is < 2 or > MaxOptions)
            return CardContent.Invalid($"A multiple-choice card needs 2 to {MaxOptions} options, none empty.");
        var correct = Correct(content);
        if (correct is null || correct.Count == 0 || correct.Distinct().Count() != correct.Count || correct.Any(i => i < 0 || i >= options.Count))
            return CardContent.Invalid("Mark at least one right option, each once.");
        if (content["explanation"] is { } e && !CardContent.IsString(e))
            return CardContent.Invalid("The explanation must be text.");
        return Result.Success();
    }

    public JsonObject ForReview(JsonObject content) => new()
    {
        ["question"] = content["question"]!.GetValue<string>(),
        ["options"] = content["options"]!.DeepClone(),
        ["multiple"] = Correct(content)!.Count > 1,
    };

    public static IReadOnlyList<int>? Correct(JsonObject content)
    {
        if (content["correct"] is not JsonArray array) return null;
        var indexes = new List<int>();
        foreach (var node in array)
        {
            if (node is not JsonValue v || v.GetValueKind() != JsonValueKind.Number || !v.TryGetValue<int>(out var i)) return null;
            indexes.Add(i);
        }
        return indexes;
    }
}

/// <summary>{ question, answer, accept[]? }: a short typed answer; accept lists other right spellings.</summary>
public sealed class ShortAnswerCardKind : ICardKind
{
    public string Key => "short-answer";
    // ponytail: the ai grader (spec) arrives in E3; until then exact suggests and the user confirms.
    public string DefaultGrader => ExactGrader.GraderKey;

    public Result Validate(JsonObject content)
    {
        if (!CardContent.Text(content, "question") || !CardContent.Text(content, "answer"))
            return CardContent.Invalid("A short-answer card needs a question and an answer.");
        if (content["accept"] is not null && CardContent.Texts(content, "accept") is null)
            return CardContent.Invalid("Other accepted answers must be a list of texts.");
        return Result.Success();
    }

    public JsonObject ForReview(JsonObject content) => new() { ["question"] = content["question"]!.GetValue<string>() };
}

/// <summary>{ prompt, keyPoints[] }: the user explains in their own words.</summary>
public sealed class ExplainCardKind : ICardKind
{
    public string Key => "explain";
    // ponytail: the ai grader (spec) arrives in E3; until then the user rates against the key points.
    public string DefaultGrader => SelfGrader.GraderKey;

    public Result Validate(JsonObject content) =>
        CardContent.Text(content, "prompt") && CardContent.Texts(content, "keyPoints") is { Count: > 0 }
            ? Result.Success()
            : CardContent.Invalid("An explain card needs a prompt and at least one key point.");

    public JsonObject ForReview(JsonObject content) => new() { ["prompt"] = content["prompt"]!.GetValue<string>() };
}

internal static class CardContent
{
    public const int MaxText = 4000;

    public static bool IsString(JsonNode node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.String;

    public static bool Text(JsonObject content, string name) =>
        content[name] is { } node && IsString(node) && node.GetValue<string>() is { } s && !string.IsNullOrWhiteSpace(s) && s.Length <= MaxText;

    public static IReadOnlyList<string>? Texts(JsonObject content, string name)
    {
        if (content[name] is not JsonArray array) return null;
        var texts = new List<string>();
        foreach (var node in array)
        {
            if (node is null || !IsString(node)) return null;
            var s = node.GetValue<string>();
            if (string.IsNullOrWhiteSpace(s) || s.Length > MaxText) return null;
            texts.Add(s);
        }
        return texts;
    }

    public static Result Invalid(string detail) => Result.Failure([StudyErrors.InvalidCardContent(detail)]);
}
