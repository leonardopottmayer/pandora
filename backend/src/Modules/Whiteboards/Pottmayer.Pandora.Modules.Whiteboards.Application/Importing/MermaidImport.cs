using System.Text;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// Reads Mermaid code: drops front matter, <c>%%</c> comments and directives, finds the diagram type in the first line
/// and hands the statements (with their line numbers) to the matching importer.
/// </summary>
internal static partial class MermaidImport
{
    public static void Run(string source, DiagramBuilder builder)
    {
        var lines = Lines(source);
        if (lines.Count == 0) throw new ImportException("the code is empty");
        var (first, header) = lines[0];
        var words = header.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var body = lines.Skip(1).ToList();
        switch (words[0])
        {
            case "flowchart" or "graph":
                var direction = (words.Length > 1 ? words[1].ToUpperInvariant() : "TD") switch
                {
                    "TD" or "TB" => FlowDirection.Down,
                    "BT" => FlowDirection.Up,
                    "LR" => FlowDirection.Right,
                    "RL" => FlowDirection.Left,
                    var other => throw new ImportException($"line {first}: unknown direction {other}"),
                };
                // A flowchart statement may also end with ';'.
                new MermaidFlowchart(builder).Run(direction, [.. body.SelectMany(l => Split(l.Text).Select(s => (l.Line, s)))]);
                return;
            case "sequenceDiagram":
                new MermaidSequence(builder).Run(body);
                return;
            case "classDiagram" or "classDiagram-v2":
                new MermaidClass(builder).Run(body);
                return;
            case "erDiagram":
                new MermaidEr(builder).Run(body);
                return;
            default:
                throw new ImportException($"line {first}: {MermaidFlowchart.Short(words[0])} diagrams are not imported; flowchart, sequenceDiagram, classDiagram and erDiagram are");
        }
    }

    /// <summary>The non-empty lines, trimmed, with comments, front matter and <c>%%{…}%%</c> directives taken out.</summary>
    private static List<(int Line, string Text)> Lines(string source)
    {
        var all = source.Replace("\r", "").Split('\n');
        var start = 0;
        if (all.Length > 0 && all[0].Trim() == "---")
        {
            var close = Array.FindIndex(all, 1, l => l.Trim() == "---");
            if (close > 0) start = close + 1;
        }

        var lines = new List<(int, string)>();
        for (var i = start; i < all.Length; i++)
        {
            var text = Comment().Replace(all[i], "").Trim();
            if (text.Length > 0) lines.Add((i + 1, text));
        }

        return lines;
    }

    /// <summary>A line cut at the ';'s that are outside quotes and brackets.</summary>
    private static IEnumerable<string> Split(string line)
    {
        var depth = 0;
        var quoted = false;
        var part = new StringBuilder();
        foreach (var c in line)
        {
            if (c == '"') quoted = !quoted;
            else if (!quoted && c is '[' or '(' or '{') depth++;
            else if (!quoted && c is ']' or ')' or '}') depth = Math.Max(0, depth - 1);
            if (c == ';' && !quoted && depth == 0)
            {
                if (part.ToString().Trim() is { Length: > 0 } done) yield return done;
                part.Clear();
            }
            else part.Append(c);
        }

        if (part.ToString().Trim() is { Length: > 0 } last) yield return last;
    }

    [GeneratedRegex("%%.*$")]
    private static partial Regex Comment();
}
