using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>The document checks (common fields and rich text) and the item edits agents make.</summary>
public sealed class BoardDocumentTests
{
    private const string Sticky =
        """{"id":"a","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,"style":{"fill":"yellow"},"text":[]}""";

    private static string Doc(params string[] items) => $$"""{"version":1,"items":[{{string.Join(",", items)}}]}""";

    private static JsonObject Parsed(params string[] items) => BoardDocument.Parse(Doc(items)).Value!;

    [Fact]
    public void An_empty_board_parses()
    {
        var parsed = BoardDocument.Parse(BoardDocument.Empty);
        Assert.False(parsed.IsFailure);
        Assert.Equal(0, BoardDocument.ItemCount(parsed.Value!));
    }

    [Theory]
    [InlineData("not json", "it is not valid JSON")]
    [InlineData("[]", "it is not a JSON object")]
    [InlineData("""{"version":2,"items":[]}""", "version must be 1")]
    [InlineData("""{"version":1}""", "items must be an array")]
    [InlineData("""{"version":1,"items":[1]}""", "items[0] must be an object")]
    [InlineData("""{"version":1,"items":[{"type":"sticky","x":0,"y":0,"w":1,"h":1,"rotation":0,"z":0}]}""", "items[0].id must be a non-empty string")]
    [InlineData("""{"version":1,"items":[{"id":"a","x":0,"y":0,"w":1,"h":1,"rotation":0,"z":0}]}""", "items[0].type must be a non-empty string")]
    [InlineData("""{"version":1,"items":[{"id":"a","type":"s","x":"0","y":0,"w":1,"h":1,"rotation":0,"z":0}]}""", "items[0].x must be a number")]
    [InlineData("""{"version":1,"items":[{"id":"a","type":"s","x":0,"y":0,"w":0,"h":1,"rotation":0,"z":0}]}""", "items[0].w must be positive")]
    public void Names_the_first_problem(string json, string problem)
    {
        var parsed = BoardDocument.Parse(json);
        Assert.True(parsed.IsFailure);
        Assert.Contains(problem, Assert.Single(parsed.Errors).Message);
    }

    [Fact]
    public void Repeated_ids_are_refused()
    {
        var parsed = BoardDocument.Parse(Doc(Sticky, Sticky));
        Assert.Contains("items[1].id a is repeated", Assert.Single(parsed.Errors).Message);
    }

    [Fact]
    public void Unknown_types_and_fields_are_kept()
    {
        var item = """{"id":"x","type":"mindmap","x":1,"y":2,"w":3,"h":4,"rotation":0,"z":0,"branches":[{"a":1}],"plugin":"acme"}""";
        var parsed = BoardDocument.Parse(Doc(item));
        Assert.False(parsed.IsFailure);
        Assert.Equal(JsonNode.Parse(item)!.ToJsonString(), BoardDocument.Items(parsed.Value!)[0]!.ToJsonString());
    }

    [Fact]
    public void Adding_fills_the_defaults_on_top()
    {
        var document = Parsed(Sticky);
        var added = BoardItems.Add(document, [
            new NewBoardItem("shape", "basic.diamond", 300, 0, null, null, JsonValue.Create("Yes?\nNo"), "blue", null),
            new NewBoardItem("sticky", null, 0, 300, null, null, null, null, null),
        ]);

        Assert.False(added.IsFailure);
        Assert.Equal(2, added.Value!.Count);
        var shape = BoardDocument.Items(document)[1]!.AsObject();
        Assert.Equal("basic.diamond", shape["shape"]!.GetValue<string>());
        Assert.Equal(160, shape["w"]!.GetValue<double>());
        Assert.Equal(2, shape["z"]!.GetValue<double>());
        Assert.Equal("gray", shape["style"]!["stroke"]!.GetValue<string>());
        Assert.Equal("Yes?\nNo", BoardText.PlainText(shape["text"]));
        var sticky = BoardDocument.Items(document)[2]!.AsObject();
        Assert.Equal("yellow", sticky["style"]!["fill"]!.GetValue<string>());
        Assert.Equal(3, sticky["z"]!.GetValue<double>());
        Assert.Null(BoardDocument.Check(document));
    }

    [Theory]
    [InlineData("circle", null, null, "type circle must be sticky, shape, text, icon, code, grid, card, connector, frame, swimlane, group, image or pen")]
    [InlineData("shape", "Rectangle", null, "shape must be library.name")]
    [InlineData("shape", null, "purpleish", "fill must be a palette color or #rrggbb")]
    public void Adding_refuses_bad_items(string type, string? shape, string? fill, string problem)
    {
        var added = BoardItems.Add(Parsed(), [new NewBoardItem(type, shape, 0, 0, null, null, null, fill, null)]);
        Assert.Contains(problem, Assert.Single(added.Errors).Message);
    }

    [Fact]
    public void Updating_touches_only_the_named_fields()
    {
        var withExtra = Sticky.Replace("\"text\":[]", "\"text\":[],\"locked\":true");
        var document = Parsed(withExtra);

        var error = BoardItems.Update(document, [new BoardItemChange("a", 50, null, null, null, -90, JsonValue.Create("Hi"), "#ff0000", null, null, "left")]);

        Assert.Null(error);
        var item = BoardDocument.Items(document)[0]!.AsObject();
        Assert.Equal(50, item["x"]!.GetValue<double>());
        Assert.Equal(0, item["y"]!.GetValue<double>());
        Assert.Equal(270, item["rotation"]!.GetValue<double>());
        Assert.Equal("Hi", BoardText.PlainText(item["text"]));
        Assert.Equal("left", item["style"]!["align"]!.GetValue<string>());
        Assert.Equal("#ff0000", item["style"]!["fill"]!.GetValue<string>());
        Assert.True(item["locked"]!.GetValue<bool>());
    }

    [Fact]
    public void Updating_refuses_unknown_ids_and_shape_fields_on_stickies()
    {
        Assert.Equal("Whiteboards.ItemNotFound",
            BoardItems.Update(Parsed(Sticky), [new BoardItemChange("z", 1, null, null, null, null, null, null, null, null)])!.Code);
        Assert.Contains("a is not a shape",
            BoardItems.Update(Parsed(Sticky), [new BoardItemChange("a", null, null, null, null, null, null, null, null, "basic.ellipse")])!.Message);
    }

    [Fact]
    public void Deleting_removes_the_items()
    {
        var document = Parsed(Sticky, Sticky.Replace("\"id\":\"a\"", "\"id\":\"b\""));
        Assert.Equal(["a"], BoardItems.Delete(document, ["a"]).Value!);
        Assert.Equal("b", BoardDocument.Items(document)[0]!["id"]!.GetValue<string>());
        Assert.Equal("Whiteboards.ItemNotFound", Assert.Single(BoardItems.Delete(document, ["a"]).Errors).Code);
    }

    [Fact]
    public void Plain_text_round_trips_through_rich_text()
    {
        var rich = BoardText.FromPlain("one\n\nthree");
        Assert.Equal(3, rich.Count);
        Assert.Empty(rich[1]!["content"]!.AsArray());
        Assert.Equal("one\n\nthree", BoardText.PlainText(rich));
        Assert.Empty(BoardText.FromPlain(""));
    }

    private const string Formatted = """
        [{"type":"paragraph","content":[{"text":"Launch "},{"text":"plan","marks":[{"type":"bold"}]}]},
         {"type":"bulleted","content":[{"text":"Docs"}],"children":[
           {"type":"numbered","content":[{"text":"API","marks":[{"type":"link","attrs":{"href":"https://example.com"}}]}]},
           {"type":"numbered","content":[{"text":"Guide","marks":[{"type":"color","attrs":{"color":"red"}}]}]}]},
         {"type":"bulleted","content":[{"text":"Site","marks":[{"type":"future-mark"}]}]}]
        """;

    [Fact]
    public void Rich_text_in_notes_format_is_read_and_shown_as_plain_text()
    {
        var read = BoardText.Read(JsonNode.Parse(Formatted));

        Assert.False(read.IsFailure);
        Assert.Equal("Launch plan\n- Docs\n  1. API\n  2. Guide\n- Site", BoardText.PlainText(read.Value));
        Assert.Equal(JsonNode.Parse(Formatted)!.ToJsonString(), read.Value!.ToJsonString());
    }

    [Theory]
    [InlineData("""[{"type":"paragraph","content":[{"text":"x","marks":[{"type":"link","attrs":{"href":"javascript:alert(1)"}}]}]}]""", "http, https or mailto")]
    [InlineData("""[{"type":"paragraph","content":[{"text":"x","marks":[{"type":"highlight","attrs":{"color":"neon"}}]}]}]""", "palette color")]
    [InlineData("""[{"type":"paragraph","content":[{"text":"x"}],"children":[]}]""", "a paragraph has no children")]
    [InlineData("""[{"type":"paragraph","content":[{"text":1}]}]""", "string text")]
    [InlineData("""[{"content":[]}]""", "needs a type")]
    [InlineData("""{"type":"paragraph"}""", "string or an array of blocks")]
    [InlineData("""[{"type":"bulleted","content":[],"children":[{"type":"bulleted","content":[],"children":[{"type":"bulleted","content":[],"children":[{"type":"bulleted","content":[]}]}]}]}]""", "at most 3 levels")]
    public void Bad_rich_text_is_refused(string json, string problem)
    {
        var read = BoardText.Read(JsonNode.Parse(json));
        Assert.Contains(problem, Assert.Single(read.Errors).Message);
    }

    [Fact]
    public void Text_longer_than_the_limit_is_refused()
    {
        var problem = BoardText.Check(BoardText.FromPlain(new string('a', BoardText.MaxChars + 1)));
        Assert.Contains("longer than", problem);
    }

    [Fact]
    public void A_saved_document_with_a_bad_link_is_refused()
    {
        var item = Sticky.Replace("\"text\":[]",
            """ "text":[{"type":"paragraph","content":[{"text":"x","marks":[{"type":"link","attrs":{"href":"javascript:x"}}]}]}]""".Trim());
        var parsed = BoardDocument.Parse(Doc(item));
        Assert.Contains("items[0].text", Assert.Single(parsed.Errors).Message);
    }

    [Fact]
    public void An_unknown_align_is_refused()
    {
        var added = BoardItems.Add(Parsed(), [new NewBoardItem("sticky", null, 0, 0, null, null, null, null, null, "justify")]);
        Assert.Contains("align must be left, center or right", Assert.Single(added.Errors).Message);
    }

    private static string Connector(string from, string to, string extra = "") =>
        $$"""{"id":"c","type":"connector","z":5,"from":{{from}},"to":{{to}}{{extra}}}""";

    private static readonly string StickyB = Sticky.Replace("\"id\":\"a\"", "\"id\":\"b\"");

    [Fact]
    public void A_connector_has_no_position_of_its_own_but_a_sticky_still_needs_one()
    {
        var connector = Connector("""{"item":"a","anchor":"right"}""", """{"x":400,"y":10}""",
            ""","routing":"elbow","style":{"stroke":"red","strokeWidth":"l","dash":"dotted","startArrow":"none","endArrow":"diamond"},"label":[{"type":"paragraph","content":[{"text":"yes"}]}] """.Trim());
        Assert.False(BoardDocument.Parse(Doc(Sticky, connector)).IsFailure);

        var parsed = BoardDocument.Parse(Doc("""{"id":"a","type":"sticky","z":1}"""));
        Assert.Contains("items[0].x must be a number", Assert.Single(parsed.Errors).Message);
    }

    [Theory]
    [InlineData("""{"item":"nope"}""", """{"x":0,"y":0}""", "", "from: item nope is not on the board")]
    [InlineData("""{"item":"c"}""", """{"x":0,"y":0}""", "", "cannot attach to itself")]
    [InlineData("""{"item":"a","anchor":"middle"}""", """{"x":0,"y":0}""", "", "anchor must be")]
    [InlineData("""{"x":0}""", """{"x":0,"y":0}""", "", "from: must name an item or have numbers x and y")]
    [InlineData("""{"x":0,"y":0}""", "7", "", "to: must be { item, anchor } or { x, y }")]
    [InlineData("""{"item":"a"}""", """{"item":"b"}""", ""","routing":"zigzag" """, "routing must be straight, curved or elbow")]
    [InlineData("""{"item":"a"}""", """{"item":"b"}""", ""","style":{"endArrow":"star"}""", "endArrow must be")]
    [InlineData("""{"item":"a"}""", """{"item":"b"}""", ""","style":{"strokeWidth":"xl"}""", "strokeWidth must be s, m or l")]
    [InlineData("""{"item":"a"}""", """{"item":"b"}""", ""","style":{"stroke":"neon"}""", "stroke must be a palette color")]
    [InlineData("""{"item":"a"}""", """{"item":"b"}""", ""","label":7""", "label: it must be an array of blocks")]
    public void Bad_connectors_are_refused(string from, string to, string extra, string problem)
    {
        var parsed = BoardDocument.Parse(Doc(Sticky, StickyB, Connector(from, to, extra.Trim())));
        var message = Assert.Single(parsed.Errors).Message;
        Assert.Contains("(connector c)", message);
        Assert.Contains(problem, message);
    }

    [Fact]
    public void A_connector_cannot_attach_to_another_connector()
    {
        var other = Connector("""{"x":0,"y":0}""", """{"x":9,"y":9}""").Replace("\"id\":\"c\"", "\"id\":\"d\"");
        var parsed = BoardDocument.Parse(Doc(other, Connector("""{"item":"d"}""", """{"x":0,"y":0}""")));
        Assert.Contains("item d is a connector", Assert.Single(parsed.Errors).Message);
    }

    [Fact]
    public void One_call_adds_shapes_and_the_connector_between_them_by_key()
    {
        var document = Parsed();
        var added = BoardItems.Add(document, [
            new NewBoardItem("connector", From: new ConnectorEnd("start", "right"), To: new ConnectorEnd("end"), Label: JsonValue.Create("go")),
            new NewBoardItem("shape", X: 0, Y: 0, Key: "start"),
            new NewBoardItem("shape", X: 300, Y: 0, Key: "end"),
        ]);

        Assert.False(added.IsFailure);
        var ids = added.Value!;
        var connector = BoardDocument.Items(document)[0]!.AsObject();
        Assert.Equal(ids[1], connector["from"]!["item"]!.GetValue<string>());
        Assert.Equal("right", connector["from"]!["anchor"]!.GetValue<string>());
        Assert.Equal(ids[2], connector["to"]!["item"]!.GetValue<string>());
        Assert.Equal("auto", connector["to"]!["anchor"]!.GetValue<string>());
        Assert.Equal("straight", connector["routing"]!.GetValue<string>());
        Assert.Equal("triangle", connector["style"]!["endArrow"]!.GetValue<string>());
        Assert.Null(connector["x"]);
        Assert.Equal("go", BoardText.PlainText(connector["label"]));
        Assert.Null(BoardDocument.Check(document));
    }

    [Theory]
    [InlineData(10.0, null, "a connector has no x, y, w or h")]
    [InlineData(null, "a", "used once per call")]
    public void Adding_refuses_bad_connectors(double? x, string? repeatedKey, string problem)
    {
        var items = new List<NewBoardItem> { new("connector", X: x, From: new ConnectorEnd(X: 0, Y: 0), To: new ConnectorEnd(X: 1, Y: 1)) };
        if (repeatedKey is not null) items.AddRange([new("sticky", X: 0, Y: 0, Key: repeatedKey), new("sticky", X: 0, Y: 0, Key: repeatedKey)]);
        Assert.Contains(problem, Assert.Single(BoardItems.Add(Parsed(), items).Errors).Message);
    }

    [Fact]
    public void A_connector_changes_its_ends_and_line_and_refuses_a_position()
    {
        var document = Parsed(Sticky, StickyB, Connector("""{"item":"a"}""", """{"x":0,"y":0}"""));

        Assert.Null(BoardItems.Update(document, [new BoardItemChange("c", To: new ConnectorEnd("b", "left"), Routing: "curved", Dash: "dashed")]));
        var connector = BoardDocument.Items(document)[2]!.AsObject();
        Assert.Equal("b", connector["to"]!["item"]!.GetValue<string>());
        Assert.Equal("curved", connector["routing"]!.GetValue<string>());
        Assert.Equal("dashed", connector["style"]!["dash"]!.GetValue<string>());

        Assert.Contains("c is a connector", BoardItems.Update(document, [new BoardItemChange("c", X: 5)])!.Message);
        Assert.Contains("a is not a connector", BoardItems.Update(document, [new BoardItemChange("a", Routing: "elbow")])!.Message);
    }

    [Fact]
    public void Deleting_an_item_deletes_its_connectors()
    {
        var other = Connector("""{"x":0,"y":0}""", """{"item":"b"}""").Replace("\"id\":\"c\"", "\"id\":\"d\"");
        var document = Parsed(Sticky, StickyB, Connector("""{"item":"a"}""", """{"x":0,"y":0}"""), other);

        var removed = BoardItems.Delete(document, ["a"]);

        Assert.Equal(["a", "c"], removed.Value!);
        Assert.Equal(["b", "d"], BoardDocument.Items(document).Select(i => i!["id"]!.GetValue<string>()));
        Assert.Null(BoardDocument.Check(document));
    }

    [Theory]
    [InlineData("  Plan  ", "Plan")]
    [InlineData("", null)]
    public void Board_names_are_trimmed_and_required(string name, string? expected)
    {
        var created = Board.Create(Guid.NewGuid(), name, TimeProvider.System);
        Assert.Equal(expected, created.IsFailure ? null : created.Value!.Name);
    }
}
