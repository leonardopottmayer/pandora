using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Shape libraries, text sections, swimlanes and connector ends (spec Q7).</summary>
public sealed class ShapeLibraryTests
{
    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    private static JsonObject Item(JsonObject doc, string id) =>
        BoardDocument.Items(doc).OfType<JsonObject>().Single(i => BoardDocument.AsString(i["id"]) == id);

    private static double N(JsonNode? node) => BoardDocument.IsNumber(node, out var n) ? n : double.NaN;

    private static Dictionary<string, JsonNode> Sections(params (string Key, string Text)[] sections) =>
        sections.ToDictionary(s => s.Key, s => (JsonNode)JsonValue.Create(s.Text)!);

    private static string AddOne(JsonObject doc, NewBoardItem item)
    {
        var added = BoardItems.Add(doc, [item]);
        Assert.False(added.IsFailure, added.IsFailure ? added.Errors[0].Message : null);
        return added.Value![0];
    }

    private static string Problem(JsonObject doc, NewBoardItem item)
    {
        var added = BoardItems.Add(doc, [item]);
        Assert.True(added.IsFailure);
        return added.Errors[0].Message;
    }

    [Fact]
    public void The_catalog_names_every_library_once()
    {
        var shapes = ShapeCatalog.Shapes;
        Assert.Equal(shapes.Count, shapes.Select(s => s.Name).Distinct().Count());
        Assert.Equal(["basic", "flowchart", "org", "mindmap", "bpmn", "uml", "er", "dfd", "vsm", "ai"], shapes.Select(s => s.Library).Distinct());
        Assert.All(shapes, s =>
        {
            Assert.True(s.W > 0 && s.H > 0, s.Name);
            Assert.True(s.Fill is null || BoardItems.IsColor(s.Fill), s.Name);
            Assert.True(s.Stroke is null || BoardItems.IsColor(s.Stroke), s.Name);
        });
        Assert.Equal(["attributes", "methods"], ShapeCatalog.Find("uml.class")!.SectionKeys);
    }

    [Fact]
    public void A_library_shape_takes_its_size_and_colors_from_the_catalog()
    {
        var doc = Empty();
        var id = AddOne(doc, new NewBoardItem("shape", Shape: "bpmn.start-event", X: 0, Y: 0));
        var item = Item(doc, id);
        Assert.Equal(50, N(item["w"]));
        Assert.Equal(50, N(item["h"]));
        Assert.Equal("green", BoardDocument.AsString(item["style"]!["stroke"]));

        // Given values win; a shape outside the catalog keeps the basic defaults.
        var other = Item(doc, AddOne(doc, new NewBoardItem("shape", Shape: "future.thing", X: 0, Y: 0, W: 70, Fill: "blue")));
        Assert.Equal(70, N(other["w"]));
        Assert.Equal(100, N(other["h"]));
        Assert.Equal("blue", BoardDocument.AsString(other["style"]!["fill"]));
    }

    [Fact]
    public void A_shape_keeps_its_sections_and_reads_them_as_plain_text()
    {
        var doc = Empty();
        var id = AddOne(doc, new NewBoardItem("shape", Shape: "uml.class", X: 0, Y: 0, Text: "Order",
            Sections: Sections(("attributes", "- id: int\n- total: decimal"), ("methods", "+ pay()"))));
        var item = Item(doc, id);
        Assert.Equal(200, N(item["w"]));
        Assert.Equal(2, ((JsonArray)item["sections"]!["attributes"]!).Count);
        Assert.Null(BoardDocument.Check(doc));
        Assert.Equal("Order\nattributes: - id: int; - total: decimal\nmethods: + pay()",
            BoardText.PlainTextWithSections(item["text"], item["sections"]));

        // Changing one section leaves the others; an empty text removes it.
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Sections: Sections(("methods", "")))]));
        Assert.Null(item["sections"]!["methods"]);
        Assert.NotNull(item["sections"]!["attributes"]);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Sections: Sections(("attributes", "")))]));
        Assert.Null(item["sections"]);
    }

    [Fact]
    public void Sections_name_only_the_shapes_own_keys()
    {
        var doc = Empty();
        Assert.Contains("uml.class has the sections attributes, methods",
            Problem(doc, new NewBoardItem("shape", Shape: "uml.class", X: 0, Y: 0, Sections: Sections(("role", "x")))));
        Assert.Contains("no sections",
            Problem(doc, new NewBoardItem("shape", Shape: "basic.rectangle", X: 0, Y: 0, Sections: Sections(("role", "x")))));
        Assert.Contains("sections are for shapes",
            Problem(doc, new NewBoardItem("sticky", X: 0, Y: 0, Sections: Sections(("role", "x")))));
    }

    [Theory]
    [InlineData(""","sections":[] """, "sections: it must be an object")]
    [InlineData(""","sections":{"role":"x"} """, "sections: role: it must be an array")]
    public void A_document_with_bad_sections_is_refused(string sections, string problem)
    {
        var json = $$"""{"version":1,"items":[{"id":"a","type":"shape","shape":"org.person","x":0,"y":0,"w":10,"h":10,"rotation":0,"z":1{{sections}}}]}""";
        var parsed = BoardDocument.Parse(json);
        Assert.True(parsed.IsFailure);
        Assert.Contains(problem, parsed.Errors[0].Message);
    }

    [Fact]
    public void A_swimlane_holds_items_and_carries_them_when_it_moves()
    {
        var doc = Empty();
        var ids = BoardItems.Add(doc,
        [
            new NewBoardItem("frame", X: -100, Y: -100, W: 2000, H: 1000, Key: "f"),
            new NewBoardItem("swimlane", X: 0, Y: 0, Title: "Order", Key: "pool", Parent: "f",
                Lanes: [new SwimlaneLane("Customer"), new SwimlaneLane("Shop", 2)]),
            new NewBoardItem("shape", Shape: "bpmn.task", X: 200, Y: 50, Parent: "pool"),
        ]).Value!;
        var pool = Item(doc, ids[1]);
        Assert.Equal(1200, N(pool["w"]));
        Assert.Equal("horizontal", BoardDocument.AsString(pool["direction"]));
        Assert.Equal(2, N(pool["lanes"]![1]!["size"]));
        Assert.Null(BoardDocument.Check(doc));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(ids[1], X: 100, Y: 10)]));
        Assert.Equal(300, N(Item(doc, ids[2])["x"]));
        Assert.Equal(60, N(Item(doc, ids[2])["y"]));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(ids[1], Lanes: [new SwimlaneLane("Only")], Direction: "vertical")]));
        Assert.Single((JsonArray)pool["lanes"]!);
        Assert.Equal("vertical", BoardDocument.AsString(pool["direction"]));
        Assert.Contains("1 to 20 lanes", BoardItems.Update(doc, [new BoardItemChange(ids[1], Lanes: [])])!.Message);

        // Deleting the pool deletes what it holds (Q4 D4).
        Assert.Equal(2, BoardItems.Delete(doc, [ids[1]]).Value!.Count);
    }

    [Theory]
    [InlineData(""","lanes":[] """, "lanes must be a list")]
    [InlineData(""","lanes":[{"title":"a","size":0}] """, "size must be positive")]
    [InlineData(""","lanes":[{"title":"a","size":1}],"direction":"diagonal" """, "direction must be horizontal or vertical")]
    [InlineData(""","lanes":[{"title":"a","size":1}],"parent":"g" """, "a swimlane's parent can only be a frame")]
    public void A_bad_swimlane_is_refused(string fields, string problem)
    {
        var json = $$"""{"version":1,"items":[{"id":"g","type":"group","z":1},{"id":"s","type":"sticky","x":0,"y":0,"w":10,"h":10,"rotation":0,"z":2,"parent":"g"},{"id":"p","type":"swimlane","x":0,"y":0,"w":10,"h":10,"rotation":0,"z":3{{fields}}}]}""";
        var parsed = BoardDocument.Parse(json);
        Assert.True(parsed.IsFailure);
        Assert.Contains(problem, parsed.Errors[0].Message);
    }

    [Fact]
    public void Connectors_take_the_new_ends()
    {
        var doc = Empty();
        var ids = BoardItems.Add(doc,
        [
            new NewBoardItem("shape", Shape: "er.entity", X: 0, Y: 0, Key: "a"),
            new NewBoardItem("shape", Shape: "er.entity", X: 400, Y: 0, Key: "b"),
            new NewBoardItem("connector", From: new ConnectorEnd("a"), To: new ConnectorEnd("b"), StartArrow: "er-one", EndArrow: "er-zero-many"),
        ]);
        Assert.False(ids.IsFailure);
        Assert.Null(BoardDocument.Check(doc));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(ids.Value![2], EndArrow: "er-lots")]));
        Assert.Contains("triangle-open", BoardDocument.Check(doc)!.Message);
    }
}
