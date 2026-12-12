using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// Mermaid's flowchart (<c>flowchart</c>/<c>graph</c>): nodes become pack shapes, links connectors, subgraphs frames,
/// placed by <see cref="GraphLayout"/>. Styles (<c>style</c>, <c>classDef</c>, <c>class</c>, <c>:::</c>) give fill,
/// stroke and text color.
/// </summary>
internal sealed partial class MermaidFlowchart(DiagramBuilder builder)
{
    private sealed class Node(string id)
    {
        public string Id { get; } = id;
        public string Text { get; set; } = id;
        public string Shape { get; set; } = "flowchart.process";
        public bool Defined { get; set; }
        public string? Subgraph { get; set; }
        public List<string> Classes { get; } = [];
        public Dictionary<string, string> Style { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed record Subgraph(string Id, string Title, string? Parent);

    private sealed record Link(string From, string To, string? Label, string Dash, string Width, string Start, string End);

    // The shapes by their brackets, longest opening first; the second string is the closing.
    private static readonly (string Open, string Close, string Shape)[] Brackets =
    [
        ("(((", ")))", "basic.ellipse"), ("([", "])", "flowchart.terminator"), ("((", "))", "basic.ellipse"),
        ("[[", "]]", "flowchart.predefined"), ("[(", ")]", "flowchart.database"), ("{{", "}}", "flowchart.preparation"),
        ("[/", "/]", "flowchart.data"), ("[/", "\\]", "basic.trapezoid"), ("[\\", "\\]", "flowchart.data"),
        ("[\\", "/]", "flowchart.manual-operation"), ("[", "]", "flowchart.process"), ("(", ")", "basic.rounded"),
        ("{", "}", "flowchart.decision"), (">", "]", "basic.chevron"),
    ];

    private static readonly Dictionary<string, (double W, double H)> Sizes = new()
    {
        ["flowchart.process"] = (160, 80), ["basic.rounded"] = (160, 80), ["flowchart.terminator"] = (160, 60),
        ["flowchart.predefined"] = (160, 80), ["flowchart.database"] = (120, 100), ["basic.ellipse"] = (100, 100),
        ["flowchart.decision"] = (160, 110), ["flowchart.preparation"] = (160, 80), ["flowchart.data"] = (160, 80),
        ["basic.trapezoid"] = (160, 80), ["flowchart.manual-operation"] = (160, 80), ["basic.chevron"] = (160, 80),
    };

    private readonly Dictionary<string, Node> _nodes = new(StringComparer.Ordinal);
    private readonly List<Subgraph> _subgraphs = [];
    private readonly Stack<Subgraph> _open = new();
    private readonly List<Link> _links = [];
    private readonly Dictionary<string, Dictionary<string, string>> _classDefs = new(StringComparer.Ordinal);

    public void Run(FlowDirection direction, IReadOnlyList<(int Line, string Text)> statements)
    {
        foreach (var (line, text) in statements)
        {
            if (_nodes.Count > DiagramBuilder.MaxNodes) throw new ImportException($"more than {DiagramBuilder.MaxNodes} nodes");
            Statement(line, text);
        }

        if (_open.Count > 0) builder.Warn($"subgraph {_open.Peek().Title} has no end");
        Build(direction);
    }

    private void Statement(int line, string text)
    {
        var word = FirstWord().Match(text).Value;
        switch (word)
        {
            case "subgraph":
                OpenSubgraph(text[8..].Trim());
                return;
            case "end":
                if (_open.Count > 0) _open.Pop();
                else builder.Warn($"line {line}: end without a subgraph");
                return;
            case "direction" or "accTitle" or "accDescr":
                return;
            case "classDef":
            {
                var parts = text[8..].Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                    foreach (var name in parts[0].Split(','))
                        _classDefs[name] = Props(parts[1]);
                return;
            }
            case "class":
            {
                var parts = text[5..].Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                    foreach (var id in parts[0].Split(','))
                        NodeOf(id.Trim()).Classes.Add(parts[1].Trim());
                return;
            }
            case "style":
            {
                var parts = text[5..].Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                    foreach (var (k, v) in Props(parts[1]))
                        NodeOf(parts[0]).Style[k] = v;
                return;
            }
            case "linkStyle" or "click":
                builder.Warn($"line {line}: {word} is not imported");
                return;
        }

        if (!Chain(text)) builder.Warn($"line {line}: not understood: {Short(text)}");
    }

    private void OpenSubgraph(string rest)
    {
        string id, title;
        var named = SubgraphNamed().Match(rest);
        if (named.Success) (id, title) = (named.Groups[1].Value, Clean(named.Groups[2].Value));
        else if (SingleWord().IsMatch(rest)) (id, title) = (rest, rest);
        else (id, title) = ($"subgraph-{_subgraphs.Count + 1}", Clean(rest));
        var subgraph = new Subgraph(id, title, _open.Count > 0 ? _open.Peek().Id : null);
        _subgraphs.Add(subgraph);
        _open.Push(subgraph);
    }

    /// <summary>A node group, then (a link and a node group)*: <c>a &amp; b --&gt; c --&gt;|yes| d</c>.</summary>
    private bool Chain(string text)
    {
        var pos = 0;
        var group = Group(text, ref pos);
        if (group is null) return false;
        while (true)
        {
            SkipSpace(text, ref pos);
            if (pos >= text.Length) return true;
            var link = LinkAt(text, ref pos);
            if (link is null) return false;
            var next = Group(text, ref pos);
            if (next is null) return false;
            foreach (var from in group)
                foreach (var to in next)
                    _links.Add(link with { From = from, To = to });
            group = next;
        }
    }

    private List<string>? Group(string text, ref int pos)
    {
        var ids = new List<string>();
        while (true)
        {
            var id = NodeAt(text, ref pos);
            if (id is null) return null;
            ids.Add(id);
            SkipSpace(text, ref pos);
            if (pos < text.Length && text[pos] == '&') pos++;
            else return ids;
        }
    }

    private string? NodeAt(string text, ref int pos)
    {
        var match = NodeId().Match(text, pos);
        if (!match.Success) return null;
        pos = match.Index + match.Length;
        var node = NodeOf(match.Groups[1].Value);

        if (pos < text.Length && text[pos] == '@' && pos + 1 < text.Length && text[pos + 1] == '{')
        {
            var close = text.IndexOf('}', pos);
            pos = close < 0 ? text.Length : close + 1;
            builder.Warn($"the shape syntax @{{…}} of {node.Id} is not imported");
        }

        foreach (var (open, close, shape) in Brackets)
        {
            if (string.CompareOrdinal(text, pos, open, 0, open.Length) != 0) continue;
            var start = pos + open.Length;
            var search = start;
            // A quoted label may hold the closing characters.
            if (start < text.Length && text[start] == '"')
            {
                var quote = text.IndexOf('"', start + 1);
                if (quote > 0) search = quote + 1;
            }

            var end = text.IndexOf(close, search, StringComparison.Ordinal);
            if (end < 0) continue;
            node.Text = Clean(text[start..end]);
            node.Shape = shape;
            node.Defined = true;
            pos = end + close.Length;
            break;
        }

        var classMatch = NodeClass().Match(text, pos);
        if (classMatch.Success)
        {
            node.Classes.Add(classMatch.Groups[1].Value);
            pos += classMatch.Length;
        }

        if (_open.Count > 0) node.Subgraph ??= _open.Peek().Id;
        return node.Id;
    }

    private static Link? LinkAt(string text, ref int pos)
    {
        // A label inside the link: -- text -->, == text ==>, -. text .->
        var inside = TextLink().Match(text, pos);
        if (inside.Success)
        {
            pos = inside.Index + inside.Length;
            var close = inside.Groups[4].Value;
            var body = inside.Groups[2].Value;
            var tip = close.EndsWith('>') ? "triangle" : close.EndsWith('o') ? "circle" : "none";
            return Make(inside.Groups[1].Success, body, tip, Clean(inside.Groups[3].Value));
        }

        var plain = PlainLink().Match(text, pos);
        if (!plain.Success) return null;
        pos = plain.Index + plain.Length;
        var end = plain.Groups[3].Value switch { ">" => "triangle", "o" => "circle", _ => "none" };
        return Make(plain.Groups[1].Success, plain.Groups[2].Value, end, plain.Groups[4].Success ? Clean(plain.Groups[4].Value) : null);

        static Link Make(bool back, string body, string end, string? label) => new(
            "", "", string.IsNullOrWhiteSpace(label) ? null : label,
            body.Contains('.') ? "dashed" : "solid", body.StartsWith('=') ? "l" : "m", back ? "triangle" : "none", end);
    }

    private Node NodeOf(string id)
    {
        if (!_nodes.TryGetValue(id, out var node)) _nodes[id] = node = new Node(id);
        return node;
    }

    private void Build(FlowDirection direction)
    {
        // An id that names a subgraph and was never drawn as a node is the subgraph itself: links go to its frame.
        var subgraphIds = _subgraphs.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var nodes = _nodes.Values.Where(n => !(subgraphIds.Contains(n.Id) && !n.Defined)).ToList();
        if (nodes.Count == 0 && _subgraphs.Count == 0) throw new ImportException("the flowchart has no nodes");

        var sizes = nodes.ToDictionary(n => n.Id, n =>
        {
            var (w, h) = Sizes[n.Shape];
            return n.Shape == "basic.ellipse"
                ? Square(DiagramBuilder.Fit(n.Text, w, h, 1.3))
                : DiagramBuilder.Fit(n.Text, w, h, n.Shape == "flowchart.decision" ? 1.5 : 1);
        });
        var layout = GraphLayout.Run(new(
            [.. nodes.Select(n => (n.Id, sizes[n.Id].W, sizes[n.Id].H, n.Subgraph))],
            [.. _links.Select(l => (l.From, l.To))],
            [.. _subgraphs.Select(s => (s.Id, s.Parent))],
            direction));

        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        var n = 0;
        foreach (var subgraph in _subgraphs)
        {
            var id = ids[subgraph.Id] = $"f{++n}";
            builder.Box(id, "frame", layout.Clusters[subgraph.Id], new JsonObject { ["title"] = subgraph.Title });
        }

        foreach (var node in nodes)
        {
            var id = ids[node.Id] = $"n{++n}";
            var props = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in new[] { "default" }.Concat(node.Classes))
                if (_classDefs.TryGetValue(name, out var def))
                    foreach (var (k, v) in def) props[k] = v;
            foreach (var (k, v) in node.Style) props[k] = v;

            var style = new JsonObject();
            if (DiagramBuilder.Color(props.GetValueOrDefault("fill")) is { } fill) style["fill"] = fill;
            if (DiagramBuilder.Color(props.GetValueOrDefault("stroke")) is { } stroke) style["stroke"] = stroke;
            if (props.TryGetValue("stroke-width", out var width)) style["strokeWidth"] = DiagramBuilder.Width(DiagramBuilder.Number(width));
            if (props.ContainsKey("stroke-dasharray")) style["dash"] = "dashed";
            var data = new JsonObject { ["shape"] = node.Shape, ["text"] = DiagramBuilder.Rich(node.Text, DiagramBuilder.Color(props.GetValueOrDefault("color"))) };
            if (style.Count > 0) data["style"] = style;
            builder.Box(id, "shape", layout.Nodes[node.Id], data, node.Subgraph is { } s ? ids[s] : null);
        }

        foreach (var link in _links)
        {
            if (!ids.TryGetValue(link.From, out var from) || !ids.TryGetValue(link.To, out var to)) continue;
            builder.Connector($"e{++n}", from, to, DiagramBuilder.Line(link.Dash, link.Start, link.End, link.Width), link.Label);
        }
    }

    private static (double W, double H) Square((double W, double H) size) => (Math.Max(size.W, size.H), Math.Max(size.W, size.H));

    private static Dictionary<string, string> Props(string text) =>
        text.TrimEnd(';').Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split(':', 2))
            .Where(p => p.Length == 2)
            .GroupBy(p => p[0].Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last()[1].Trim(), StringComparer.OrdinalIgnoreCase);

    private static void SkipSpace(string text, ref int pos)
    {
        while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
    }

    /// <summary>A label as shown: quotes off, line breaks from <c>&lt;br&gt;</c>, entities decoded.</summary>
    internal static string Clean(string text)
    {
        var value = text.Trim();
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"') value = value[1..^1];
        if (value.Length >= 2 && value[0] == '`' && value[^1] == '`') value = value[1..^1];
        value = LineBreak().Replace(value, "\n").Replace("#quot;", "\"");
        return System.Net.WebUtility.HtmlDecode(value).Trim();
    }

    internal static string Short(string text) => text.Length > 60 ? text[..57] + "…" : text;

    [GeneratedRegex(@"^\S+")]
    private static partial Regex FirstWord();

    [GeneratedRegex(@"^([\w.-]+)\s*\[(.*)\]$")]
    private static partial Regex SubgraphNamed();

    [GeneratedRegex(@"^[\w.-]+$")]
    private static partial Regex SingleWord();

    [GeneratedRegex(@"\G\s*([\p{L}\p{N}_]+(?:[-.][\p{L}\p{N}_]+)*)")]
    private static partial Regex NodeId();

    [GeneratedRegex(@"\G:::([\w-]+)")]
    private static partial Regex NodeClass();

    [GeneratedRegex(@"\G\s*(<)?(--|==|-\.)(?![-=.>])\s*([^|]+?)\s*(-{2,}>|-{3,}|={2,}>|={3,}|\.-+>|\.-+|--[ox]|==[ox])(?=[\s\p{L}\p{N}_""]|$)")]
    private static partial Regex TextLink();

    [GeneratedRegex(@"\G\s*(<)?(-{2,}|={2,}|-\.+-)(>|o(?=[\s|])|x(?=[\s|]))?(?:\s*\|([^|]*)\|)?")]
    private static partial Regex PlainLink();

    [GeneratedRegex(@"<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();
}

/// <summary>An import that cannot go on; its message names the problem.</summary>
public sealed class ImportException(string message) : Exception(message);
