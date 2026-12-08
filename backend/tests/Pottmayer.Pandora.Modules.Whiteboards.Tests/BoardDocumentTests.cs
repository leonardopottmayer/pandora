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
    [InlineData("circle", null, null, "type circle must be sticky or shape")]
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
        Assert.Null(BoardItems.Delete(document, ["a"]));
        Assert.Equal("b", BoardDocument.Items(document)[0]!["id"]!.GetValue<string>());
        Assert.Equal("Whiteboards.ItemNotFound", BoardItems.Delete(document, ["a"])!.Code);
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

    [Theory]
    [InlineData("  Plan  ", "Plan")]
    [InlineData("", null)]
    public void Board_names_are_trimmed_and_required(string name, string? expected)
    {
        var created = Board.Create(Guid.NewGuid(), name, TimeProvider.System);
        Assert.Equal(expected, created.IsFailure ? null : created.Value!.Name);
    }
}
