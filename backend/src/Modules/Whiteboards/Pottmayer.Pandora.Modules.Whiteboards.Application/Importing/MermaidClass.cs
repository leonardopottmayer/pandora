using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// Mermaid's <c>classDiagram</c>: each class a <c>uml.class</c> shape with its attributes and methods (an interface
/// <c>uml.interface</c>, an enumeration <c>uml.enum</c>), relations as connectors with UML ends, namespaces as frames.
/// </summary>
internal sealed partial class MermaidClass(DiagramBuilder builder)
{
    private sealed class Class(string name)
    {
        public string Name { get; } = name;
        public string? Stereotype { get; set; }
        public List<string> Members { get; } = [];
        public string? Namespace { get; set; }
    }

    private sealed record Relation(string From, string To, string Start, string End, string Dash, string? Label);

    private readonly Dictionary<string, Class> _classes = new(StringComparer.Ordinal);
    private readonly List<Relation> _relations = [];
    private readonly List<string> _namespaces = [];
    private FlowDirection _direction = FlowDirection.Down;

    public void Run(IReadOnlyList<(int Line, string Text)> lines)
    {
        Class? body = null;
        string? space = null;
        foreach (var (line, raw) in lines)
        {
            var text = raw;
            if (body is not null)
            {
                if (text.StartsWith('}')) { body = null; continue; }
                if (Annotation().Match(text) is { Success: true } inner) body.Stereotype = inner.Groups[1].Value;
                else body.Members.Add(Member(text));
                continue;
            }

            if (text == "}") { space = null; continue; }
            if (text.StartsWith("direction ")) { _direction = Direction(text[10..].Trim()); continue; }
            if (text.StartsWith("note") || text.StartsWith("click ") || text.StartsWith("link ") || text.StartsWith("callback ") || text.StartsWith("style ") || text.StartsWith("classDef ") || text.StartsWith("cssClass "))
            {
                builder.Warn($"line {line}: {text.Split(' ')[0]} is not imported");
                continue;
            }

            if (NamespaceLine().Match(text) is { Success: true } ns)
            {
                space = ns.Groups[1].Value;
                _namespaces.Add(space);
                continue;
            }

            if (Annotation().Match(text) is { Success: true, Groups: var g } && g[2].Success)
            {
                ClassOf(g[2].Value, space).Stereotype = g[1].Value;
                continue;
            }

            if (ClassLine().Match(text) is { Success: true } declared)
            {
                var c = ClassOf(declared.Groups[1].Value, space);
                if (declared.Groups[2].Success) c.Stereotype = declared.Groups[2].Value;
                if (declared.Groups[3].Success) body = c;
                continue;
            }

            if (RelationLine().Match(text) is { Success: true } relation)
            {
                var token = relation.Groups[3].Value;
                var label = string.Join("  ", new[] { relation.Groups[2].Value, relation.Groups[6].Value.Trim(), relation.Groups[4].Value }.Where(s => s.Length > 0));
                _relations.Add(new Relation(
                    ClassOf(relation.Groups[1].Value, space).Name, ClassOf(relation.Groups[5].Value, space).Name,
                    End(LeftEnd().Match(token).Value), End(RightEnd().Match(token).Value),
                    token.Contains("..") ? "dashed" : "solid", label.Length > 0 ? label : null));
                continue;
            }

            if (MemberLine().Match(text) is { Success: true } member)
            {
                ClassOf(member.Groups[1].Value, space).Members.Add(Member(member.Groups[2].Value));
                continue;
            }

            builder.Warn($"line {line}: not understood: {MermaidFlowchart.Short(text)}");
        }

        if (_classes.Count == 0) throw new ImportException("the class diagram has no classes");
        if (_classes.Count > DiagramBuilder.MaxNodes) throw new ImportException($"more than {DiagramBuilder.MaxNodes} classes");
        Build();
    }

    private void Build()
    {
        var shapes = _classes.Values.ToDictionary(c => c.Name, c =>
        {
            var kind = c.Stereotype?.ToLowerInvariant() switch
            {
                "interface" => "uml.interface",
                "enumeration" or "enum" => "uml.enum",
                _ => "uml.class",
            };
            var title = c.Stereotype is { } s && kind == "uml.class" ? $"«{s}»\n{c.Name}" : c.Name;
            var lines = c.Members.Count + title.Split('\n').Length + (kind == "uml.class" ? 2 : 1);
            var (w, _) = DiagramBuilder.Fit(string.Join('\n', c.Members.Prepend(title)), 200, 0);
            return (Kind: kind, Title: title, W: w, H: Math.Max(kind == "uml.class" ? 160 : 130, lines * 22 + 30));
        });

        var layout = GraphLayout.Run(new(
            [.. _classes.Values.Select(c => (c.Name, shapes[c.Name].W, shapes[c.Name].H, c.Namespace))],
            [.. _relations.Select(r => (r.From, r.To))],
            [.. _namespaces.Distinct().Select(n => (n, (string?)null))],
            _direction));

        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        var n = 0;
        foreach (var space in _namespaces.Distinct())
            builder.Box(ids["ns:" + space] = $"f{++n}", "frame", layout.Clusters[space], new JsonObject { ["title"] = space });

        foreach (var c in _classes.Values)
        {
            var shape = shapes[c.Name];
            var attributes = c.Members.Where(m => !m.Contains('(')).ToList();
            var methods = c.Members.Where(m => m.Contains('(')).ToList();
            var sections = shape.Kind switch
            {
                "uml.interface" => new JsonObject { ["methods"] = DiagramBuilder.Rich(string.Join('\n', c.Members)) },
                "uml.enum" => new JsonObject { ["values"] = DiagramBuilder.Rich(string.Join('\n', c.Members)) },
                _ => new JsonObject { ["attributes"] = DiagramBuilder.Rich(string.Join('\n', attributes)), ["methods"] = DiagramBuilder.Rich(string.Join('\n', methods)) },
            };
            var data = new JsonObject { ["shape"] = shape.Kind, ["text"] = DiagramBuilder.Rich(shape.Title), ["sections"] = sections };
            builder.Box(ids[c.Name] = $"n{++n}", "shape", layout.Nodes[c.Name], data, c.Namespace is { } s ? ids["ns:" + s] : null);
        }

        foreach (var r in _relations)
            builder.Connector($"e{++n}", ids[r.From], ids[r.To], DiagramBuilder.Line(r.Dash, r.Start, r.End), r.Label, "straight");
    }

    private Class ClassOf(string name, string? space)
    {
        name = Generic().Replace(name.Trim().Trim('`'), "<$1>");
        if (!_classes.TryGetValue(name, out var c)) _classes[name] = c = new Class(name) { Namespace = space };
        return c;
    }

    /// <summary>A member as shown: generics in angle brackets, the static and abstract marks (<c>$</c>, <c>*</c>) kept as Mermaid writes them.</summary>
    private static string Member(string text) => Generic().Replace(text.Trim(), "<$1>");

    private static string End(string marker) => marker switch
    {
        "<|" or "|>" => "triangle-open",
        "*" => "diamond",
        "o" => "diamond-open",
        "<" or ">" => "arrow",
        _ => "none",
    };

    private static FlowDirection Direction(string value) => value.ToUpperInvariant() switch
    {
        "LR" => FlowDirection.Right,
        "RL" => FlowDirection.Left,
        "BT" => FlowDirection.Up,
        _ => FlowDirection.Down,
    };

    [GeneratedRegex(@"^namespace\s+([\w.]+)\s*\{$")]
    private static partial Regex NamespaceLine();

    [GeneratedRegex(@"^<<\s*(\w+)\s*>>\s*([\w~`<>]+)?$")]
    private static partial Regex Annotation();

    [GeneratedRegex(@"^class\s+([\w~`<>,]+)(?:\s*<<\s*(\w+)\s*>>)?\s*(\{)?\s*(?:\[.*\])?$")]
    private static partial Regex ClassLine();

    [GeneratedRegex(@"^([\w~`]+)\s*(?:""([^""]*)"")?\s*(<\|--|<\|\.\.|\*--|o--|<--|<\.\.|--\|>|\.\.\|>|--\*|--o|-->|\.\.>|--|\.\.)\s*(?:""([^""]*)"")?\s*([\w~`]+)\s*(?::\s*(.*))?$")]
    private static partial Regex RelationLine();

    [GeneratedRegex(@"^([\w~`]+)\s*:\s*(.+)$")]
    private static partial Regex MemberLine();

    [GeneratedRegex(@"^(<\||\*|o|<)")]
    private static partial Regex LeftEnd();

    [GeneratedRegex(@"(\|>|\*|o|>)$")]
    private static partial Regex RightEnd();

    [GeneratedRegex(@"~([^~]+)~")]
    private static partial Regex Generic();
}
