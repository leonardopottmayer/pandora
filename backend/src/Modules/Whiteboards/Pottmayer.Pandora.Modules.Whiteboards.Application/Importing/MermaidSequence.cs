using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// Mermaid's <c>sequenceDiagram</c> as one <c>sequence</c> item: participants and actors, messages, notes and the
/// alt/opt/loop/par fragments (critical and break come in as opt). Activations are left to the board, which works
/// them out from the messages.
/// </summary>
internal sealed partial class MermaidSequence(DiagramBuilder builder)
{
    private const int MaxParticipants = 20, MaxSteps = 200, MaxFragments = 50, MaxText = 200, MaxName = 100;

    private sealed class Fragment(string kind, string label, int line)
    {
        public string Kind { get; } = kind;
        public string Label { get; } = label;
        public int Line { get; } = line;
        public int First { get; set; } = -1;
        public List<(int Step, string Label)> Branches { get; } = [];
        public string? PendingBranch { get; set; }
    }

    private readonly List<(string Key, string Id, string Name, string Kind)> _participants = [];
    private readonly List<JsonObject> _steps = [];
    private readonly List<JsonObject> _fragments = [];
    private readonly Stack<Fragment> _open = new();

    public void Run(IReadOnlyList<(int Line, string Text)> lines)
    {
        foreach (var (line, text) in lines) Statement(line, text);
        while (_open.Count > 0) Close(_open.Pop());
        if (_participants.Count == 0) throw new ImportException("the sequence diagram has no participants");

        var data = new JsonObject
        {
            ["participants"] = new JsonArray([.. _participants.Select(p => (JsonNode)new JsonObject { ["id"] = p.Id, ["name"] = p.Name, ["kind"] = p.Kind })]),
            ["steps"] = new JsonArray([.. _steps]),
        };
        if (_fragments.Count > 0) data["fragments"] = new JsonArray([.. _fragments]);
        // The board fits the height to the steps; this is close enough until it does.
        builder.Box("sequence", "sequence", new Box(0, 0, Math.Max(360, 180 * _participants.Count), 120 + 50 * _steps.Count), data);
    }

    private void Statement(int line, string text)
    {
        var word = text.Split(' ', 2)[0];
        var rest = text.Length > word.Length ? text[word.Length..].Trim() : "";
        switch (word)
        {
            case "participant" or "actor":
                Declare(rest, word);
                return;
            case "create" when rest.StartsWith("participant ") || rest.StartsWith("actor "):
                Statement(line, rest);
                return;
            case "autonumber" or "activate" or "deactivate" or "destroy" or "title" or "accTitle" or "accDescr" or "links" or "link" or "properties" or "details":
                return;
            case "box":
                _open.Push(new Fragment("box", "", line));
                return;
            case "rect":
                _open.Push(new Fragment("rect", "", line));
                return;
            case "alt" or "opt" or "loop" or "par":
                _open.Push(new Fragment(word, rest, line));
                return;
            case "critical" or "break":
                _open.Push(new Fragment("opt", $"{word} {rest}".Trim(), line));
                return;
            case "else" or "and" or "option":
                if (_open.Count > 0) _open.Peek().PendingBranch = rest.Length > 0 ? rest : word;
                else builder.Warn($"line {line}: {word} outside a fragment");
                return;
            case "end":
                if (_open.Count > 0) Close(_open.Pop());
                else builder.Warn($"line {line}: end without a block");
                return;
        }

        var note = NoteLine().Match(text);
        if (note.Success)
        {
            var who = note.Groups[2].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var step = new JsonObject { ["kind"] = "note", ["from"] = Participant(who[0]), ["text"] = Text(note.Groups[3].Value) };
            if (who.Length > 1) step["to"] = Participant(who[^1]);
            AddStep(step);
            return;
        }

        var message = MessageLine().Match(text);
        if (message.Success)
        {
            var arrow = message.Groups[2].Value;
            var kind = arrow.EndsWith(')') || arrow.EndsWith('x') ? "async" : arrow.StartsWith("--") ? "reply" : "sync";
            AddStep(new JsonObject
            {
                ["kind"] = kind,
                ["from"] = Participant(message.Groups[1].Value),
                ["to"] = Participant(message.Groups[3].Value),
                ["text"] = Text(message.Groups[4].Value),
            });
            return;
        }

        builder.Warn($"line {line}: not understood: {MermaidFlowchart.Short(text)}");
    }

    private void Declare(string rest, string word)
    {
        var alias = AliasLine().Match(rest);
        var key = alias.Success ? alias.Groups[1].Value : rest;
        var name = alias.Success ? alias.Groups[2].Value : rest;
        var id = Participant(key, name);
        var at = _participants.FindIndex(p => p.Id == id);
        _participants[at] = _participants[at] with { Name = Name(name), Kind = word == "actor" ? "actor" : "participant" };
    }

    /// <summary>The id of a participant, declared on first use.</summary>
    private string Participant(string key, string? name = null)
    {
        key = key.Trim();
        var found = _participants.FindIndex(p => p.Key == key);
        if (found >= 0) return _participants[found].Id;
        if (_participants.Count == MaxParticipants) throw new ImportException($"more than {MaxParticipants} participants");
        var id = $"p{_participants.Count + 1}";
        _participants.Add((key, id, Name(name ?? key), "participant"));
        return id;
    }

    private void AddStep(JsonObject step)
    {
        if (_steps.Count == MaxSteps) throw new ImportException($"more than {MaxSteps} messages and notes");
        step["id"] = $"s{_steps.Count + 1}";
        var index = _steps.Count;
        _steps.Add(step);
        foreach (var fragment in _open)
        {
            if (fragment.First < 0) fragment.First = index;
            if (fragment.PendingBranch is { } label)
            {
                fragment.Branches.Add((index, label));
                fragment.PendingBranch = null;
            }
        }
    }

    private void Close(Fragment fragment)
    {
        if (fragment.Kind is "box" or "rect") return;
        if (fragment.First < 0) return;
        if (_fragments.Count == MaxFragments) throw new ImportException($"more than {MaxFragments} fragments");
        var data = new JsonObject
        {
            ["id"] = $"g{_fragments.Count + 1}",
            ["kind"] = fragment.Kind,
            ["from"] = _steps[fragment.First]["id"]!.GetValue<string>(),
            ["to"] = _steps[^1]["id"]!.GetValue<string>(),
        };
        if (fragment.Label.Length > 0) data["label"] = Text(fragment.Label);
        if (fragment.Branches.Count > 0)
            data["branches"] = new JsonArray([.. fragment.Branches.Select(b => (JsonNode)new JsonObject
            {
                ["step"] = _steps[b.Step]["id"]!.GetValue<string>(), ["label"] = Text(b.Label),
            })]);
        _fragments.Add(data);
    }

    private static string Text(string text)
    {
        var value = MermaidFlowchart.Clean(text).Replace('\n', ' ');
        return value.Length > MaxText ? value[..MaxText] : value;
    }

    private static string Name(string text)
    {
        var value = MermaidFlowchart.Clean(text).Replace('\n', ' ');
        return value.Length > MaxName ? value[..MaxName] : value;
    }

    [GeneratedRegex(@"^(.+?)\s+as\s+(.+)$")]
    private static partial Regex AliasLine();

    [GeneratedRegex(@"^note\s+(right of|left of|over)\s+([^:]+):(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex NoteLine();

    [GeneratedRegex(@"^([^-+:<>]+?)\s*(-->>|->>|-->|->|--x|-x|--\)|-\))\s*[+-]?\s*([^:]+?)\s*:(.*)$")]
    private static partial Regex MessageLine();
}
