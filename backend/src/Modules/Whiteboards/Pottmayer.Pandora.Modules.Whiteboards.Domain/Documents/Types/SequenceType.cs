using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A UML sequence diagram, laid out by the board: its <c>participants</c> (an <c>id</c>, a <c>name</c> and a
/// <c>kind</c>, participant or actor), its <c>steps</c> in order (messages <c>sync</c>, <c>async</c> or <c>reply</c>
/// <c>from</c> one participant <c>to</c> another or itself, and <c>note</c>s over one or a span of them) and its
/// <c>fragments</c> (<c>alt</c>, <c>opt</c>, <c>loop</c>, <c>par</c> from one step to another, with <c>branches</c>).
/// </summary>
public sealed partial class SequenceType : IBoardItemType
{
    public const int MaxParticipants = 20;
    public const int MaxSteps = 200;
    public const int MaxFragments = 50;
    public const int MaxNameLength = 100;
    public const int MaxTextLength = 200;

    private static readonly string[] Keys = ["participants", "steps", "fragments", "style"];
    private static readonly string[] ParticipantKeys = ["id", "name", "kind"];
    private static readonly string[] ParticipantKinds = ["participant", "actor"];
    private static readonly string[] StepKeys = ["id", "kind", "from", "to", "text"];
    private static readonly string[] StepKinds = ["sync", "async", "reply", "note"];
    private static readonly string[] FragmentKeys = ["id", "kind", "label", "from", "to", "branches"];
    private static readonly string[] FragmentKinds = ["alt", "opt", "loop", "par"];
    private static readonly string[] BranchKeys = ["step", "label"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.FontSize, ItemStyle.Font];

    public string Name => "sequence";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (CheckParticipants(data["participants"], out var participants) is { } participantProblem) return participantProblem;
        if (CheckSteps(data["steps"], participants, out var steps) is { } stepProblem) return stepProblem;
        if (CheckFragments(data["fragments"], steps) is { } fragmentProblem) return fragmentProblem;
        return ItemStyle.Check(data["style"], Style);
    }

    private static string? CheckParticipants(JsonNode? node, out HashSet<string> ids)
    {
        ids = new HashSet<string>(StringComparer.Ordinal);
        if (node is not JsonArray list || list.Count is 0 or > MaxParticipants)
            return $"data.participants must be a list of 1 to {MaxParticipants} participants";
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.participants[{i}]";
            if (list[i] is not JsonObject participant) return $"{at} must be an object";
            if (Json.UnknownKey(participant, ParticipantKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(ParticipantKeys)}";
            if (NewId(participant["id"], ids) is { } idProblem) return $"{at}.id {idProblem}";
            if (Text(participant["name"], MaxNameLength, required: true) is { } nameProblem) return $"{at}.name {nameProblem}";
            if (!Json.AbsentOrOneOf(participant["kind"], ParticipantKinds)) return $"{at}.kind must be {Json.List(ParticipantKinds)}";
        }
        return null;
    }

    /// <summary>The steps, checked against the participants; <paramref name="order"/> gives each step id its place.</summary>
    private static string? CheckSteps(JsonNode? node, HashSet<string> participants, out Dictionary<string, int> order)
    {
        order = new Dictionary<string, int>(StringComparer.Ordinal);
        if (node is null) return null;
        if (node is not JsonArray list || list.Count > MaxSteps) return $"data.steps must be a list of at most {MaxSteps} steps";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.steps[{i}]";
            if (list[i] is not JsonObject step) return $"{at} must be an object";
            if (Json.UnknownKey(step, StepKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(StepKeys)}";
            if (NewId(step["id"], ids) is { } idProblem) return $"{at}.id {idProblem}";
            if (!Json.AbsentOrOneOf(step["kind"], StepKinds) || step["kind"] is null) return $"{at}.kind must be {Json.List(StepKinds)}";
            var note = Json.AsString(step["kind"]) == "note";
            if (!participants.Contains(Json.AsString(step["from"]) ?? string.Empty)) return $"{at}.from must name a participant";
            if (step["to"] is null ? !note : !participants.Contains(Json.AsString(step["to"]) ?? string.Empty))
                return $"{at}.to must name a participant";
            if (Text(step["text"], MaxTextLength, required: false) is { } textProblem) return $"{at}.text {textProblem}";
            order[Json.AsString(step["id"])!] = i;
        }
        return null;
    }

    private static string? CheckFragments(JsonNode? node, Dictionary<string, int> steps)
    {
        if (node is null) return null;
        if (node is not JsonArray list || list.Count > MaxFragments) return $"data.fragments must be a list of at most {MaxFragments} fragments";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.fragments[{i}]";
            if (list[i] is not JsonObject fragment) return $"{at} must be an object";
            if (Json.UnknownKey(fragment, FragmentKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(FragmentKeys)}";
            if (NewId(fragment["id"], ids) is { } idProblem) return $"{at}.id {idProblem}";
            if (fragment["kind"] is null || !Json.AbsentOrOneOf(fragment["kind"], FragmentKinds)) return $"{at}.kind must be {Json.List(FragmentKinds)}";
            if (Text(fragment["label"], MaxTextLength, required: false) is { } labelProblem) return $"{at}.label {labelProblem}";
            if (!steps.TryGetValue(Json.AsString(fragment["from"]) ?? string.Empty, out var from)) return $"{at}.from must name a step";
            if (!steps.TryGetValue(Json.AsString(fragment["to"]) ?? string.Empty, out var to)) return $"{at}.to must name a step";
            if (to < from) return $"{at}.to must not come before its from";
            if (fragment["branches"] is not { } branchesNode) continue;
            if (branchesNode is not JsonArray branches || branches.Count > MaxSteps) return $"{at}.branches must be a list";
            for (var b = 0; b < branches.Count; b++)
            {
                var bat = $"{at}.branches[{b}]";
                if (branches[b] is not JsonObject branch) return $"{bat} must be an object";
                if (Json.UnknownKey(branch, BranchKeys) is { } branchExtra) return $"{bat} has no field {branchExtra}; it takes {Json.List(BranchKeys)}";
                if (!steps.TryGetValue(Json.AsString(branch["step"]) ?? string.Empty, out var place) || place <= from || place > to)
                    return $"{bat}.step must name a step after the fragment's from and up to its to";
                if (Text(branch["label"], MaxTextLength, required: false) is { } branchLabel) return $"{bat}.label {branchLabel}";
            }
        }
        return null;
    }

    private static string? NewId(JsonNode? node, HashSet<string> seen)
    {
        if (Json.AsString(node) is not { } id || !Id().IsMatch(id)) return "must be 1 to 40 letters, digits, - or _";
        return seen.Add(id) ? null : $"{id} is used twice";
    }

    private static string? Text(JsonNode? node, int max, bool required)
    {
        if (node is null) return required ? "is required" : null;
        return Json.AsString(node) is { } text && text.Length <= max && (!required || text.Length > 0)
            ? null
            : $"must be text of {(required ? 1 : 0)} to {max} characters";
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,40}$")]
    private static partial Regex Id();
}
