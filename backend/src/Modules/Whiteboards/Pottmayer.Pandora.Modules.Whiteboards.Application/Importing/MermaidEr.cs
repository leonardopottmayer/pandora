using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// Mermaid's <c>erDiagram</c>: each entity a <c>dbtable</c> (attributes as columns: type, name, PK and UK, comment),
/// each relationship a connector with crow's-foot ends from its cardinalities, dashed when non-identifying.
/// </summary>
internal sealed partial class MermaidEr(DiagramBuilder builder)
{
    private sealed class Entity(string key, string name)
    {
        public string Key { get; } = key;
        public string Name { get; set; } = name;
        public List<(string Type, string Name, bool Pk, bool Uk, string? Comment)> Columns { get; } = [];
    }

    private sealed record Relationship(string From, string To, string Start, string End, string Dash, string? Label);

    private readonly Dictionary<string, Entity> _entities = new(StringComparer.Ordinal);
    private readonly List<Relationship> _relationships = [];
    private FlowDirection _direction = FlowDirection.Down;

    public void Run(IReadOnlyList<(int Line, string Text)> lines)
    {
        Entity? body = null;
        foreach (var (line, text) in lines)
        {
            if (body is not null)
            {
                if (text.StartsWith('}')) { body = null; continue; }
                if (AttributeLine().Match(text) is { Success: true } a)
                {
                    var keys = a.Groups[3].Value.ToUpperInvariant();
                    body.Columns.Add((a.Groups[1].Value, a.Groups[2].Value, keys.Contains("PK"), keys.Contains("UK"), a.Groups[4].Success ? a.Groups[4].Value : null));
                }
                else builder.Warn($"line {line}: not an attribute: {MermaidFlowchart.Short(text)}");
                continue;
            }

            if (text.StartsWith("direction ")) { _direction = text[10..].Trim().ToUpperInvariant() switch { "LR" => FlowDirection.Right, "RL" => FlowDirection.Left, "BT" => FlowDirection.Up, _ => FlowDirection.Down }; continue; }
            if (text.StartsWith("title ") || text.StartsWith("accTitle") || text.StartsWith("accDescr")) continue;

            if (EntityLine().Match(text) is { Success: true } e)
            {
                var entity = EntityOf(e.Groups[1].Value, e.Groups[2].Success ? e.Groups[2].Value : null);
                if (e.Groups[3].Success) body = entity;
                continue;
            }

            if (RelationshipLine().Match(text) is { Success: true } r)
            {
                var label = MermaidFlowchart.Clean(r.Groups[6].Value);
                _relationships.Add(new Relationship(
                    EntityOf(r.Groups[1].Value, null).Key, EntityOf(r.Groups[5].Value, null).Key,
                    Left(r.Groups[2].Value), Right(r.Groups[4].Value), r.Groups[3].Value == ".." ? "dashed" : "solid",
                    label.Length > 0 ? label : null));
                continue;
            }

            builder.Warn($"line {line}: not understood: {MermaidFlowchart.Short(text)}");
        }

        if (_entities.Count == 0) throw new ImportException("the ER diagram has no entities");
        if (_entities.Count > DiagramBuilder.MaxNodes) throw new ImportException($"more than {DiagramBuilder.MaxNodes} entities");
        Build();
    }

    private void Build()
    {
        var sizes = _entities.Values.ToDictionary(e => e.Key, e =>
        {
            var lines = e.Columns.Select(c => $"{c.Name} {c.Type}").Prepend(e.Name);
            var (w, _) = DiagramBuilder.Fit(string.Join('\n', lines), 220, 0);
            return (W: w, H: 34.0 + 24 * Math.Max(1, e.Columns.Count));
        });
        var layout = GraphLayout.Run(new(
            [.. _entities.Values.Select(e => (e.Key, sizes[e.Key].W, sizes[e.Key].H, (string?)null))],
            [.. _relationships.Select(r => (r.From, r.To))],
            [],
            _direction));

        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        var n = 0;
        foreach (var entity in _entities.Values)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var columns = new JsonArray();
            foreach (var c in entity.Columns)
            {
                if (!names.Add(c.Name)) continue;
                var column = new JsonObject { ["id"] = $"c{columns.Count + 1}", ["name"] = c.Name, ["type"] = c.Type };
                if (c.Pk) column["pk"] = true;
                if (c.Uk) column["uk"] = true;
                if (c.Comment is { Length: > 0 } comment) column["comment"] = comment;
                columns.Add(column);
            }

            builder.Box(ids[entity.Key] = $"t{++n}", "dbtable", layout.Nodes[entity.Key], new JsonObject { ["name"] = entity.Name, ["columns"] = columns });
        }

        foreach (var r in _relationships)
            builder.Connector($"e{++n}", ids[r.From], ids[r.To], DiagramBuilder.Line(r.Dash, r.Start, r.End), r.Label, "elbow");
    }

    private Entity EntityOf(string key, string? alias)
    {
        key = key.Trim().Trim('"');
        if (!_entities.TryGetValue(key, out var entity)) _entities[key] = entity = new Entity(key, key);
        if (alias is not null) entity.Name = MermaidFlowchart.Clean(alias);
        return entity;
    }

    private static string Left(string marker) => marker switch
    {
        "|o" => "er-zero-one", "||" => "er-one", "}o" => "er-zero-many", "}|" => "er-one-many", _ => "none",
    };

    private static string Right(string marker) => marker switch
    {
        "o|" => "er-zero-one", "||" => "er-one", "o{" => "er-zero-many", "|{" => "er-one-many", _ => "none",
    };

    [GeneratedRegex(@"^([\w-]+|""[^""]+"")\s*(?:\[(.+?)\])?\s*(\{)?\s*$")]
    private static partial Regex EntityLine();

    [GeneratedRegex(@"^([\w-]+|""[^""]+"")\s*(\|o|\|\||\}o|\}\|)(--|\.\.)(o\||\|\||o\{|\|\{)\s*([\w-]+|""[^""]+"")\s*:\s*(.+)$")]
    private static partial Regex RelationshipLine();

    [GeneratedRegex(@"^([\w\[\](),.-]+)\s+([\w-]+)\s*((?:\s*(?:PK|FK|UK)\s*,?)*)\s*(?:""([^""]*)"")?$", RegexOptions.IgnoreCase)]
    private static partial Regex AttributeLine();
}
