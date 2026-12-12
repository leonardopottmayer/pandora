using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// A draw.io file (<c>mxfile</c>, pages plain or compressed, or a bare <c>mxGraphModel</c>): each page a frame, side by
/// side; vertices as pack shapes or text, swimlanes and containers as frames, edges as connectors. Images and stencils
/// we have no shape for are skipped, with the edges that end on them.
/// </summary>
internal static partial class DrawioImport
{
    private const double PageGap = 200, PageMargin = 40;

    private static readonly Dictionary<string, string> Shapes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ellipse"] = "basic.ellipse", ["rhombus"] = "flowchart.decision", ["triangle"] = "basic.triangle",
        ["cylinder"] = "basic.cylinder", ["cylinder3"] = "basic.cylinder", ["hexagon"] = "basic.hexagon",
        ["parallelogram"] = "basic.parallelogram", ["cloud"] = "basic.cloud", ["trapezoid"] = "basic.trapezoid",
        ["step"] = "basic.chevron", ["process"] = "flowchart.predefined", ["document"] = "flowchart.document",
        ["dataStorage"] = "flowchart.stored-data", ["manualInput"] = "flowchart.manual-input", ["card"] = "flowchart.card",
        ["tape"] = "flowchart.paper-tape", ["delay"] = "flowchart.delay", ["display"] = "flowchart.display",
        ["internalStorage"] = "flowchart.internal-storage", ["or"] = "flowchart.or", ["sumEllipse"] = "flowchart.summing-junction",
        ["doubleEllipse"] = "basic.ellipse", ["rectangle"] = "basic.rectangle", ["label"] = "basic.rectangle",
        ["note"] = "basic.rectangle", ["callout"] = "basic.speech-bubble", ["singleArrow"] = "basic.arrow-right",
        ["doubleArrow"] = "basic.arrow-both", ["cross"] = "basic.cross", ["star"] = "basic.star",
        ["mxgraph.flowchart.terminator"] = "flowchart.terminator", ["mxgraph.flowchart.start_1"] = "flowchart.terminator",
        ["mxgraph.flowchart.start_2"] = "basic.ellipse", ["mxgraph.flowchart.process"] = "flowchart.process",
        ["mxgraph.flowchart.decision"] = "flowchart.decision", ["mxgraph.flowchart.data"] = "flowchart.data",
        ["mxgraph.flowchart.document"] = "flowchart.document", ["mxgraph.flowchart.multi-document"] = "flowchart.multi-document",
        ["mxgraph.flowchart.predefined_process"] = "flowchart.predefined", ["mxgraph.flowchart.manual_input"] = "flowchart.manual-input",
        ["mxgraph.flowchart.manual_operation"] = "flowchart.manual-operation", ["mxgraph.flowchart.preparation"] = "flowchart.preparation",
        ["mxgraph.flowchart.database"] = "flowchart.database", ["mxgraph.flowchart.delay"] = "flowchart.delay",
        ["mxgraph.flowchart.display"] = "flowchart.display", ["mxgraph.flowchart.merge_or_storage"] = "flowchart.merge",
        ["mxgraph.flowchart.on-page_reference"] = "flowchart.connector", ["mxgraph.flowchart.off-page_reference"] = "flowchart.off-page",
        ["mxgraph.flowchart.annotation_1"] = "flowchart.annotation", ["mxgraph.flowchart.annotation_2"] = "flowchart.annotation",
        ["mxgraph.flowchart.stored_data"] = "flowchart.stored-data", ["mxgraph.flowchart.internal_storage"] = "flowchart.internal-storage",
        ["mxgraph.flowchart.loop_limit"] = "flowchart.loop-limit", ["mxgraph.flowchart.sort"] = "flowchart.sort",
        ["mxgraph.flowchart.collate"] = "flowchart.collate", ["mxgraph.flowchart.extract_or_measurement"] = "flowchart.extract",
        ["mxgraph.flowchart.summing_function"] = "flowchart.summing-junction", ["mxgraph.flowchart.or"] = "flowchart.or",
        ["mxgraph.flowchart.punched_card"] = "flowchart.card", ["mxgraph.flowchart.paper_tape"] = "flowchart.paper-tape",
        ["mxgraph.flowchart.direct_data"] = "flowchart.direct-access-storage", ["mxgraph.flowchart.sequential_data"] = "flowchart.sequential-access",
    };

    private sealed record Cell(XElement Element, string Id, string? Parent, string Label, Dictionary<string, string> Style);

    public static void Run(string source, DiagramBuilder builder)
    {
        XDocument document;
        try
        {
            using var reader = XmlReader.Create(new StringReader(source), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            document = XDocument.Load(reader);
        }
        catch (XmlException e)
        {
            throw new ImportException($"the file is not draw.io XML ({e.Message})");
        }

        var root = document.Root!;
        var pages = root.Name.LocalName switch
        {
            "mxfile" => root.Elements("diagram").Select(d => (Name: (string?)d.Attribute("name") ?? "Page", Model: Model(d))).ToList(),
            "mxGraphModel" => [("Page", root)],
            _ => throw new ImportException("the file is not draw.io XML (no mxfile or mxGraphModel)"),
        };
        if (pages.Count == 0) throw new ImportException("the file has no pages");

        var state = new State(builder);
        var x = 0.0;
        foreach (var (name, model) in pages)
        {
            var width = Page(state, name, model, x);
            if (width > 0) x += width + PageGap;
        }

        if (state.Images > 0) builder.Warn($"{state.Images} image(s) left out");
        if (state.Stencils.Count > 0) builder.Warn($"shapes without a match left out: {string.Join(", ", state.Stencils.Take(10))}");
        if (state.LostEdges > 0) builder.Warn($"{state.LostEdges} connector(s) left out: their ends were left out");
    }

    private sealed class State(DiagramBuilder builder)
    {
        public DiagramBuilder Builder { get; } = builder;
        public int Next;
        public int Vertices;
        public int Images;
        public int LostEdges;
        public SortedSet<string> Stencils { get; } = [];
    }

    /// <summary>A page's graph model, unpacked when compressed (base64 of deflated, URL-encoded XML).</summary>
    private static XElement Model(XElement diagram)
    {
        if (diagram.Element("mxGraphModel") is { } plain) return plain;
        var text = diagram.Value.Trim();
        if (text.Length == 0) throw new ImportException($"page {(string?)diagram.Attribute("name")} is empty");
        try
        {
            using var deflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress);
            using var reader = new StreamReader(deflate, Encoding.UTF8);
            var xml = Uri.UnescapeDataString(reader.ReadToEnd());
            using var xmlReader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XElement.Load(xmlReader);
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or XmlException)
        {
            throw new ImportException($"page {(string?)diagram.Attribute("name")} cannot be unpacked");
        }
    }

    /// <summary>Draws one page at <paramref name="left"/>, in a frame of its own; returns the frame's width.</summary>
    private static double Page(State state, string name, XElement model, double left)
    {
        var cells = (model.Element("root")?.Elements() ?? []).Select(CellOf).OfType<Cell>().ToDictionary(c => c.Id, StringComparer.Ordinal);
        // Layers are the cells under the root cell; what sits on a layer is placed on the page.
        var rootId = cells.Values.FirstOrDefault(c => c.Parent is null)?.Id;
        var layers = cells.Values.Where(c => c.Parent == rootId && c.Id != rootId).Select(c => c.Id).ToHashSet(StringComparer.Ordinal);

        var vertices = cells.Values.Where(c => (string?)c.Element.Attribute("vertex") == "1").ToList();
        var edges = cells.Values.Where(c => (string?)c.Element.Attribute("edge") == "1").ToList();
        if (vertices.Count == 0 && edges.Count == 0) return 0;
        state.Vertices += vertices.Count;
        if (state.Vertices > DiagramBuilder.MaxNodes) throw new ImportException($"more than {DiagramBuilder.MaxNodes} shapes");

        // Absolute positions: a child's geometry is relative to its parent vertex.
        var boxes = new Dictionary<string, Box>(StringComparer.Ordinal);
        Box BoxOf(Cell cell)
        {
            if (boxes.TryGetValue(cell.Id, out var known)) return known;
            var g = cell.Element.Element("mxGeometry");
            var box = new Box(Num(g, "x"), Num(g, "y"), Math.Max(1, Num(g, "width")), Math.Max(1, Num(g, "height")));
            if (cell.Parent is { } p && !layers.Contains(p) && cells.TryGetValue(p, out var parent) && (string?)parent.Element.Attribute("vertex") == "1")
            {
                var origin = BoxOf(parent);
                box = box with { X = box.X + origin.X, Y = box.Y + origin.Y };
            }

            return boxes[cell.Id] = box;
        }

        Point2 Offset(Cell cell) => cell.Parent is { } p && cells.TryGetValue(p, out var parent) && (string?)parent.Element.Attribute("vertex") == "1"
            ? new Point2(BoxOf(parent).X, BoxOf(parent).Y) : new Point2(0, 0);

        // Edge labels are vertices inside an edge.
        var edgeIds = edges.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
        var labels = vertices.Where(v => v.Parent is { } p && edgeIds.Contains(p)).GroupBy(v => v.Parent!).ToDictionary(g => g.Key, g => string.Join(" ", g.Select(v => v.Label)));
        var drawn = vertices.Where(v => !(v.Parent is { } p && edgeIds.Contains(p))).ToList();

        var all = drawn.Select(BoxOf).ToList();
        foreach (var edge in edges) all.AddRange(EdgePoints(edge).Select(p => new Box(p.X + Offset(edge).X, p.Y + Offset(edge).Y, 0, 0)));
        if (all.Count == 0) return 0;
        var (minX, minY) = (all.Min(b => b.X), all.Min(b => b.Y));
        var (maxX, maxY) = (all.Max(b => b.X + b.W), all.Max(b => b.Y + b.H));
        // The page frame, its content moved so it starts inside it with a margin and room for the title.
        var dx = left + PageMargin - minX;
        var dy = PageMargin + GraphLayout.ClusterTitle - minY;
        var builder = state.Builder;
        var page = $"f{++state.Next}";
        builder.Box(page, "frame", new Box(Math.Round(left), 0, Math.Round(maxX - minX + PageMargin * 2), Math.Round(maxY - minY + PageMargin * 2 + GraphLayout.ClusterTitle)),
            new JsonObject { ["title"] = name.Length > 200 ? name[..200] : name });
        Box Moved(Box b) => new(Math.Round(b.X + dx), Math.Round(b.Y + dy), Math.Round(b.W), Math.Round(b.H));

        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        // Containers first so they sit under what they hold; then the rest in file order.
        var containers = drawn.Where(IsContainer).ToList();
        foreach (var cell in containers)
            builder.Box(ids[cell.Id] = $"f{++state.Next}", "frame", Moved(BoxOf(cell)), new JsonObject { ["title"] = Truncate(cell.Label.Replace('\n', ' '), 200) });

        foreach (var cell in drawn.Except(containers))
        {
            var style = cell.Style;
            if (style.ContainsKey("group")) continue;
            var parent = Container(cell, cells, ids) ?? page;
            if (style.ContainsKey("image") || style.GetValueOrDefault("shape") == "image")
            {
                state.Images++;
                continue;
            }

            if (style.ContainsKey("text") || (style.GetValueOrDefault("shape") is null && style.GetValueOrDefault("strokeColor") == "none" && style.GetValueOrDefault("fillColor") is null or "none"))
            {
                if (cell.Label.Length == 0) continue;
                var textStyle = new JsonObject { ["fill"] = "none" };
                builder.Box(ids[cell.Id] = $"v{++state.Next}", "text", Moved(BoxOf(cell)),
                    new JsonObject { ["text"] = DiagramBuilder.Rich(cell.Label, DiagramBuilder.Color(style.GetValueOrDefault("fontColor"))), ["style"] = textStyle }, parent);
                continue;
            }

            var shape = ShapeOf(style);
            if (shape is null)
            {
                state.Stencils.Add(style.GetValueOrDefault("shape") ?? "?");
                continue;
            }

            var shapeStyle = new JsonObject();
            if (DiagramBuilder.Color(style.GetValueOrDefault("fillColor")) is { } fill) shapeStyle["fill"] = fill;
            if (DiagramBuilder.Color(style.GetValueOrDefault("strokeColor")) is { } stroke) shapeStyle["stroke"] = stroke;
            if (style.ContainsKey("strokeWidth")) shapeStyle["strokeWidth"] = DiagramBuilder.Width(DiagramBuilder.Number(style["strokeWidth"]));
            if (style.GetValueOrDefault("dashed") == "1") shapeStyle["dash"] = "dashed";
            var data = new JsonObject { ["shape"] = shape };
            if (cell.Label.Length > 0) data["text"] = DiagramBuilder.Rich(cell.Label, DiagramBuilder.Color(style.GetValueOrDefault("fontColor")));
            if (shapeStyle.Count > 0) data["style"] = shapeStyle;
            var item = builder.Box(ids[cell.Id] = $"v{++state.Next}", "shape", Moved(BoxOf(cell)), data, parent);
            if (DiagramBuilder.Number(style.GetValueOrDefault("rotation")) is { } turn && turn % 360 != 0) item["rotation"] = ((turn % 360) + 360) % 360;
        }

        foreach (var edge in edges)
        {
            var source = (string?)edge.Element.Attribute("source");
            var target = (string?)edge.Element.Attribute("target");
            var g = edge.Element.Element("mxGeometry");
            var offset = Offset(edge);
            JsonObject? End(string? id, string role)
            {
                if (id is not null) return ids.TryGetValue(id, out var item) ? new JsonObject { ["item"] = item, ["anchor"] = "auto" } : null;
                var point = g?.Elements("mxPoint").FirstOrDefault(p => (string?)p.Attribute("as") == role);
                return point is null ? null : new JsonObject { ["x"] = Math.Round(Num(point, "x") + offset.X + dx), ["y"] = Math.Round(Num(point, "y") + offset.Y + dy) };
            }

            var from = End(source, "sourcePoint");
            var to = End(target, "targetPoint");
            if (from is null || to is null)
            {
                state.LostEdges++;
                continue;
            }

            var style = edge.Style;
            var line = DiagramBuilder.Line(
                style.GetValueOrDefault("dashed") == "1" ? "dashed" : "solid",
                Arrow(style.GetValueOrDefault("startArrow") ?? "none", style.GetValueOrDefault("startFill")),
                Arrow(style.GetValueOrDefault("endArrow") ?? "classic", style.GetValueOrDefault("endFill")),
                DiagramBuilder.Width(DiagramBuilder.Number(style.GetValueOrDefault("strokeWidth"))));
            if (DiagramBuilder.Color(style.GetValueOrDefault("strokeColor")) is { } color) line["stroke"] = color;
            var routing = style.GetValueOrDefault("edgeStyle") is { } edgeStyle && edgeStyle.Contains("orthogonal", StringComparison.OrdinalIgnoreCase) || style.ContainsKey("elbow")
                ? "elbow" : style.GetValueOrDefault("curved") == "1" ? "curved" : "straight";
            var label = string.Join(" ", new[] { edge.Label, labels.GetValueOrDefault(edge.Id) ?? "" }.Where(s => s.Length > 0));
            var item = state.Builder.Connector($"e{++state.Next}", "", "", line, label.Length > 0 ? label : null, routing);
            var data = (JsonObject)item["data"]!;
            data["from"] = from;
            data["to"] = to;
            var points = g?.Element("Array")?.Elements("mxPoint").ToList() ?? [];
            if (points.Count > 0 && points.Count <= 50)
                data["waypoints"] = new JsonArray([.. points.SelectMany(p => new JsonNode?[] { Math.Round(Num(p, "x") + offset.X + dx), Math.Round(Num(p, "y") + offset.Y + dy) })]);
        }

        return maxX - minX + PageMargin * 2;
    }

    private static IEnumerable<Point2> EdgePoints(Cell edge)
    {
        var g = edge.Element.Element("mxGeometry");
        if (g is null) yield break;
        foreach (var p in g.Elements("mxPoint").Concat(g.Element("Array")?.Elements("mxPoint") ?? []))
            yield return new Point2(Num(p, "x"), Num(p, "y"));
    }

    /// <summary>The frame a cell sits in: its nearest container ancestor that became a frame.</summary>
    private static string? Container(Cell cell, Dictionary<string, Cell> cells, Dictionary<string, string> ids)
    {
        var parent = cell.Parent;
        while (parent is not null && cells.TryGetValue(parent, out var p))
        {
            if (ids.TryGetValue(parent, out var frame) && IsContainer(p)) return frame;
            parent = p.Parent;
        }

        return null;
    }

    private static bool IsContainer(Cell cell) =>
        cell.Style.ContainsKey("swimlane") || cell.Style.GetValueOrDefault("shape") == "swimlane" || cell.Style.GetValueOrDefault("container") == "1" && !cell.Style.ContainsKey("group");

    private static string? ShapeOf(Dictionary<string, string> style)
    {
        if (style.GetValueOrDefault("shape") is { } shape) return Shapes.GetValueOrDefault(shape);
        foreach (var key in style.Keys)
            if (Shapes.TryGetValue(key, out var bare) && style[key] == "") return bare;
        return style.GetValueOrDefault("rounded") == "1" ? "basic.rounded" : "basic.rectangle";
    }

    private static string Arrow(string name, string? fill)
    {
        var open = fill == "0";
        return name switch
        {
            "none" or "" => "none",
            "classic" or "classicThin" or "block" or "blockThin" => open ? "triangle-open" : "triangle",
            "open" or "openThin" or "openAsync" => "arrow",
            "oval" or "circle" => open ? "circle-open" : "circle",
            "diamond" or "diamondThin" => open ? "diamond-open" : "diamond",
            "ERone" or "ERmandOne" => "er-one",
            "ERmany" => "er-many",
            "ERzeroToOne" => "er-zero-one",
            "ERzeroToMany" => "er-zero-many",
            "ERoneToMany" => "er-one-many",
            _ => "triangle",
        };
    }

    /// <summary>A cell, from an <c>mxCell</c> or the <c>object</c>/<c>UserObject</c> that wraps one (its label and id outside).</summary>
    private static Cell? CellOf(XElement element)
    {
        var cell = element.Name.LocalName == "mxCell" ? element : element.Element("mxCell");
        if (cell is null) return null;
        var id = (string?)element.Attribute("id") ?? (string?)cell.Attribute("id");
        if (id is null) return null;
        var value = (string?)element.Attribute("label") ?? (string?)cell.Attribute("value") ?? "";
        return new Cell(cell, id, (string?)cell.Attribute("parent"), Plain(value), StyleOf((string?)cell.Attribute("style")));
    }

    /// <summary><c>key=value;key;…</c> into a dictionary; a bare word (<c>ellipse</c>, <c>text</c>) maps to "".</summary>
    private static Dictionary<string, string> StyleOf(string? style)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in (style ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = part.Split('=', 2);
            map[pair[0]] = pair.Length == 2 ? pair[1] : "";
        }

        return map;
    }

    /// <summary>A label's text: HTML lines kept as lines, tags dropped, entities decoded.</summary>
    private static string Plain(string value)
    {
        var text = Breaks().Replace(value, "\n");
        text = Tags().Replace(text, "");
        text = WebUtility.HtmlDecode(text).Replace(' ', ' ');
        return string.Join('\n', text.Split('\n').Select(l => l.Trim())).Trim('\n').Trim();
    }

    private static string Truncate(string text, int max) => text.Length > max ? text[..max] : text;

    private static double Num(XElement? e, string name) =>
        double.TryParse((string?)e?.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : 0;

    private readonly record struct Point2(double X, double Y);

    [GeneratedRegex(@"<br\s*/?>|</div>|</p>|</li>", RegexOptions.IgnoreCase)]
    private static partial Regex Breaks();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();
}
