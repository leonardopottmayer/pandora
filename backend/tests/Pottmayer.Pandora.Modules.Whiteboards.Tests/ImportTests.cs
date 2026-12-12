using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public sealed class ImportTests
{
    private static readonly DiagramImport Import = new(new BoardItemTypes(BoardItemTypes.BuiltIn));

    private static ImportedDiagram Ok(DiagramFormat format, string source)
    {
        var result = Import.Run(format, source);
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Errors[0].Message);
        return result.Value;
    }

    private static List<JsonObject> Of(ImportedDiagram d, string type) => [.. d.Items.OfType<JsonObject>().Where(i => (string?)i["type"] == type)];
    private static string Text(JsonNode? rich) => string.Join("\n", rich!.AsArray().Select(b => string.Concat(b!["content"]!.AsArray().Select(r => (string?)r!["text"]))));

    [Fact]
    public void A_flowchart_becomes_shapes_connectors_and_frames()
    {
        var d = Ok(DiagramFormat.Mermaid, """
            %% an order
            flowchart LR
              A([Start]) --> B{Paid?}
              B -->|yes| C[Ship it]; B -- no --> D[(Orders)]
              C & D -.-> E((End))
              subgraph back [Back office]
                D
              end
              classDef hot fill:#f96,stroke:#333,stroke-width:4px
              class C hot
              style E fill:red
            """);
        var shapes = Of(d, "shape");
        Assert.Equal(5, shapes.Count);
        string ShapeOf(string text) => (string)shapes.Single(s => Text(s["data"]!["text"]) == text)["data"]!["shape"]!;
        Assert.Equal("flowchart.terminator", ShapeOf("Start"));
        Assert.Equal("flowchart.decision", ShapeOf("Paid?"));
        Assert.Equal("flowchart.database", ShapeOf("Orders"));
        Assert.Equal("basic.ellipse", ShapeOf("End"));
        var ship = shapes.Single(s => Text(s["data"]!["text"]) == "Ship it");
        Assert.Equal("#ff9966", (string?)ship["data"]!["style"]!["fill"]);
        Assert.Equal("l", (string?)ship["data"]!["style"]!["strokeWidth"]);

        var lines = Of(d, "connector");
        Assert.Equal(5, lines.Count);
        Assert.Contains(lines, l => l["data"]!["label"] is { } label && Text(label) == "yes");
        Assert.Contains(lines, l => l["data"]!["label"] is { } label && Text(label) == "no");
        Assert.Equal(2, lines.Count(l => (string?)l["data"]!["style"]!["dash"] == "dashed"));

        var frame = Assert.Single(Of(d, "frame"));
        Assert.Equal("Back office", (string?)frame["data"]!["title"]);
        Assert.Equal((string?)frame["id"], (string?)shapes.Single(s => Text(s["data"]!["text"]) == "Orders")["parent"]);
        // Left to right: the start is left of the end.
        Assert.True((double)shapes.Single(s => Text(s["data"]!["text"]) == "Start")["x"]! < (double)shapes.Single(s => Text(s["data"]!["text"]) == "End")["x"]!);
    }

    [Fact]
    public void A_sequence_diagram_becomes_one_sequence_item()
    {
        var d = Ok(DiagramFormat.Mermaid, """
            sequenceDiagram
              actor U as User
              participant A as API
              U->>+A: GET /orders
              alt cached
                A-->>U: 200 from cache
              else
                A->>DB: select
                DB-->>A: rows
                A-->>-U: 200
              end
              Note over A,DB: read only
            """);
        var item = Assert.Single(d.Items).AsObject();
        Assert.Equal("sequence", (string?)item["type"]);
        var data = item["data"]!;
        Assert.Equal(["User", "API", "DB"], data["participants"]!.AsArray().Select(p => (string)p!["name"]!));
        Assert.Equal("actor", (string?)data["participants"]![0]!["kind"]);
        Assert.Equal(["sync", "reply", "sync", "reply", "reply", "note"], data["steps"]!.AsArray().Select(s => (string)s!["kind"]!));
        var fragment = Assert.Single(data["fragments"]!.AsArray());
        Assert.Equal(("alt", "s2", "s5"), ((string)fragment!["kind"]!, (string)fragment["from"]!, (string)fragment["to"]!));
        Assert.Equal("s3", (string?)fragment["branches"]![0]!["step"]);
    }

    [Fact]
    public void A_class_diagram_becomes_uml_shapes_with_relations()
    {
        var d = Ok(DiagramFormat.Mermaid, """
            classDiagram
              direction LR
              class Animal {
                +String name
                +eat() void
              }
              class Swimmer {
                <<interface>>
                +swim()
              }
              Animal <|-- Duck
              Duck ..|> Swimmer
              Duck "1" *-- "2" Wing : has
              Duck : +quack()
            """);
        var shapes = Of(d, "shape");
        var animal = shapes.Single(s => Text(s["data"]!["text"]) == "Animal");
        Assert.Equal("uml.class", (string?)animal["data"]!["shape"]);
        Assert.Equal("+String name", Text(animal["data"]!["sections"]!["attributes"]));
        Assert.Equal("+eat() void", Text(animal["data"]!["sections"]!["methods"]));
        Assert.Equal("uml.interface", (string?)shapes.Single(s => Text(s["data"]!["text"]) == "Swimmer")["data"]!["shape"]);
        var lines = Of(d, "connector").Select(l => l["data"]!["style"]!).ToList();
        Assert.Contains(lines, s => (string?)s["startArrow"] == "triangle-open" && (string?)s["dash"] == "solid");
        Assert.Contains(lines, s => (string?)s["endArrow"] == "triangle-open" && (string?)s["dash"] == "dashed");
        Assert.Contains(lines, s => (string?)s["startArrow"] == "diamond");
        Assert.Contains(Of(d, "connector"), l => l["data"]!["label"] is { } label && Text(label) == "1  has  2");
    }

    [Fact]
    public void An_er_diagram_becomes_tables_with_crows_feet()
    {
        var d = Ok(DiagramFormat.Mermaid, """
            erDiagram
              CUSTOMER ||--o{ ORDER : places
              ORDER ||..|{ LINE-ITEM : contains
              CUSTOMER {
                string name PK "full name"
                string email UK
              }
              ORDER {
                int id PK
                int customer_id FK
              }
            """);
        var tables = Of(d, "dbtable");
        Assert.Equal(3, tables.Count);
        var customer = tables.Single(t => (string?)t["data"]!["name"] == "CUSTOMER");
        var name = customer["data"]!["columns"]![0]!;
        Assert.Equal(("name", "string", true, "full name"), ((string)name["name"]!, (string)name["type"]!, (bool)name["pk"]!, (string)name["comment"]!));
        Assert.True((bool)customer["data"]!["columns"]![1]!["uk"]!);
        var styles = Of(d, "connector").Select(l => l["data"]!["style"]!).ToList();
        Assert.Contains(styles, s => (string?)s["startArrow"] == "er-one" && (string?)s["endArrow"] == "er-zero-many" && (string?)s["dash"] == "solid");
        Assert.Contains(styles, s => (string?)s["endArrow"] == "er-one-many" && (string?)s["dash"] == "dashed");
    }

    private const string Drawio = """
        <mxGraphModel><root>
          <mxCell id="0"/><mxCell id="1" parent="0"/>
          <mxCell id="lane" value="Team" style="swimlane;" vertex="1" parent="1"><mxGeometry x="-100" y="0" width="400" height="300" as="geometry"/></mxCell>
          <mxCell id="a" value="&lt;b&gt;Start&lt;/b&gt;&lt;br&gt;here" style="rounded=1;fillColor=#dae8fc;strokeColor=#6c8ebf;html=1" vertex="1" parent="lane"><mxGeometry x="20" y="40" width="120" height="60" as="geometry"/></mxCell>
          <mxCell id="b" value="Ok?" style="rhombus;dashed=1" vertex="1" parent="1"><mxGeometry x="400" y="40" width="80" height="80" as="geometry"/></mxCell>
          <mxCell id="t" value="a note" style="text;html=1" vertex="1" parent="1"><mxGeometry x="400" y="200" width="80" height="20" as="geometry"/></mxCell>
          <mxCell id="i" style="shape=image;image=data:x" vertex="1" parent="1"><mxGeometry x="0" y="400" width="50" height="50" as="geometry"/></mxCell>
          <mxCell id="e1" value="go" style="edgeStyle=orthogonalEdgeStyle;endArrow=open;dashed=1" edge="1" source="a" target="b" parent="1">
            <mxGeometry relative="1" as="geometry"><Array as="points"><mxPoint x="300" y="70"/></Array></mxGeometry></mxCell>
          <mxCell id="e2" edge="1" source="b" target="i" parent="1"><mxGeometry relative="1" as="geometry"/></mxCell>
        </root></mxGraphModel>
        """;

    [Fact]
    public void A_drawio_page_becomes_a_frame_with_its_shapes()
    {
        var d = Ok(DiagramFormat.Drawio, Drawio);
        var frames = Of(d, "frame");
        Assert.Equal(["Page", "Team"], frames.Select(f => (string)f["data"]!["title"]!));
        var start = Of(d, "shape").Single(s => (string?)s["data"]!["shape"] == "basic.rounded");
        Assert.Equal("Start\nhere", Text(start["data"]!["text"]));
        Assert.Equal("#dae8fc", (string?)start["data"]!["style"]!["fill"]);
        Assert.Equal((string?)frames[1]["id"], (string?)start["parent"]);
        Assert.Equal("dashed", (string?)Of(d, "shape").Single(s => (string?)s["data"]!["shape"] == "flowchart.decision")["data"]!["style"]!["dash"]);
        Assert.Single(Of(d, "text"));
        var line = Assert.Single(Of(d, "connector"));
        Assert.Equal(("elbow", "arrow", "dashed"), ((string)line["data"]!["routing"]!, (string)line["data"]!["style"]!["endArrow"]!, (string)line["data"]!["style"]!["dash"]!));
        Assert.Equal(2, line["data"]!["waypoints"]!.AsArray().Count);
        // The child sits inside its swimlane, moved with it.
        Assert.True((double)start["x"]! >= (double)frames[1]["x"]! && (double)start["y"]! >= (double)frames[1]["y"]!);
        Assert.Contains(d.Warnings, w => w.Contains("image"));
        Assert.Contains(d.Warnings, w => w.Contains("1 connector"));
    }

    [Fact]
    public void A_compressed_drawio_file_is_unpacked()
    {
        using var bytes = new MemoryStream();
        using (var deflate = new DeflateStream(bytes, CompressionLevel.Optimal, leaveOpen: true))
            deflate.Write(Encoding.UTF8.GetBytes(Uri.EscapeDataString(Drawio)));
        var file = $"""<mxfile><diagram name="One">{Convert.ToBase64String(bytes.ToArray())}</diagram><diagram name="Two"><mxGraphModel><root><mxCell id="0"/><mxCell id="1" parent="0"/><mxCell id="x" value="Hi" style="ellipse" vertex="1" parent="1"><mxGeometry width="80" height="80" as="geometry"/></mxCell></root></mxGraphModel></diagram></mxfile>""";
        var d = Ok(DiagramFormat.Drawio, file);
        var pages = Of(d, "frame").Where(f => (string?)f["data"]!["title"] is "One" or "Two").ToList();
        Assert.Equal(2, pages.Count);
        Assert.True((double)pages[1]["x"]! > (double)pages[0]["x"]! + (double)pages[0]["w"]!);
    }

    [Theory]
    [InlineData(DiagramFormat.Mermaid, "pie title Pets\n\"Dogs\" : 3", "pie diagrams are not imported")]
    [InlineData(DiagramFormat.Mermaid, "   ", "the source is empty")]
    [InlineData(DiagramFormat.Mermaid, "flowchart XY\nA-->B", "unknown direction XY")]
    [InlineData(DiagramFormat.Drawio, "<html/>", "not draw.io XML")]
    [InlineData(DiagramFormat.Drawio, "<!DOCTYPE x [<!ENTITY e SYSTEM \"file:///c:/windows/win.ini\">]><mxfile>&e;</mxfile>", "not draw.io XML")]
    public void Bad_sources_are_refused(DiagramFormat format, string source, string expected)
    {
        var result = Import.Run(format, source);
        Assert.True(result.IsFailure);
        Assert.Contains(expected, result.Errors[0].Message);
    }

    [Fact]
    public void Lines_not_understood_are_warned_about()
    {
        var d = Ok(DiagramFormat.Mermaid, "flowchart TD\nA-->B\nlinkStyle 0 stroke:red\n???");
        Assert.Contains(d.Warnings, w => w.StartsWith("line 3: linkStyle"));
        Assert.Contains(d.Warnings, w => w.StartsWith("line 4: not understood"));
    }
}
