using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Code blocks, grids and flip cards (Whiteboards 2 W6).</summary>
public sealed class BoardStructuredTests
{
    private static string Doc(string item) =>
        $$"""{"version":1,"items":[{"id":"a","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,{{item}}}]}""";

    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    private static JsonObject Item(JsonObject doc, string id) =>
        BoardDocument.Items(doc).OfType<JsonObject>().Single(i => (string?)i["id"] == id);

    [Theory]
    [InlineData(""" "type":"code","code":"let a = 1","language":"typescript","style":{"lineNumbers":true,"codeTheme":"dark"} """, false)]
    [InlineData(""" "type":"code","language":"cobol" """, true)]
    [InlineData(""" "type":"code","code":1 """, true)]
    [InlineData(""" "type":"code","style":{"codeTheme":"neon"} """, true)]
    [InlineData(""" "type":"grid","cells":[[{},{"text":[],"fill":"blue"}]],"columns":[1,2],"header":true """, false)]
    [InlineData(""" "type":"grid","cells":[[{},{}],[{}]],"columns":[1,1] """, true)] // a short row
    [InlineData(""" "type":"grid","cells":[[{}]],"columns":[0] """, true)]
    [InlineData(""" "type":"grid","cells":[],"columns":[1] """, true)]
    [InlineData(""" "type":"grid","cells":[[{"fill":"neon"}]],"columns":[1] """, true)]
    [InlineData(""" "type":"card","text":[],"back":[],"flipped":true,"style":{"backFill":"green"} """, false)]
    [InlineData(""" "type":"card","back":"plain" """, true)]
    [InlineData(""" "type":"card","flipped":"yes" """, true)]
    public void Structured_items_are_checked_on_a_whole_save(string item, bool fails) =>
        Assert.Equal(fails, BoardDocument.Parse(Doc(item)).IsFailure);

    [Fact]
    public void A_code_block_holds_code_and_its_height_follows_its_lines()
    {
        var doc = Empty();
        var id = BoardItems.Add(doc, [new NewBoardItem("code", X: 0, Y: 0, Code: "a\nb\nc", Language: "python", LineNumbers: true)]).Value![0];
        var item = Item(doc, id);
        Assert.Equal("python", (string)item["language"]!);
        Assert.True((bool)item["style"]!["lineNumbers"]!);
        Assert.Equal(30 + 3 * 20 + 12, (double)item["h"]!);

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Code: "a", LineNumbers: false)]));
        Assert.Null(item["style"]!["lineNumbers"]);
        Assert.Equal(30 + 20 + 12, (double)item["h"]!);
        Assert.Equal("a", BoardStructured.PlainText(item));
        Assert.Null(BoardDocument.Check(doc));
    }

    [Fact]
    public void A_code_block_refuses_what_it_does_not_take()
    {
        var doc = Empty();
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("code", X: 0, Y: 0, Language: "cobol")]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("code", X: 0, Y: 0, Text: JsonValue.Create("hi"))]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("code", X: 0, Y: 0, FontSize: "l")]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("code", X: 0, Y: 0, Code: new string('x', BoardStructured.MaxCodeLength + 1))]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Code: "x")]).IsFailure);
    }

    [Fact]
    public void A_grid_takes_cells_as_strings_blocks_or_objects_and_fills_short_rows()
    {
        var doc = Empty();
        var cells = JsonNode.Parse("""[["Name", {"text": "Age", "fill": "blue"}], ["Ana"]]""");
        var id = BoardItems.Add(doc, [new NewBoardItem("grid", X: 0, Y: 0, Title: "People", Cells: cells)]).Value![0];
        var item = Item(doc, id);
        Assert.Equal(2, ((JsonArray)item["columns"]!).Count);
        Assert.Equal("blue", (string)item["cells"]![0]![1]!["fill"]!);
        Assert.Equal(2, ((JsonArray)item["cells"]![1]!).Count);
        Assert.True((bool)item["header"]!);
        Assert.Equal("People\nName | Age\nAna | ", BoardStructured.PlainText(item));
        Assert.Null(BoardDocument.Check(doc));

        // New cells three wide: the columns follow.
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Cells: JsonNode.Parse("""[["a","b","c"]]"""), Header: false, Title: "")]));
        Assert.Equal(3, ((JsonArray)item["columns"]!).Count);
        Assert.Null(item["header"]);
        Assert.Null(item["title"]);
        Assert.Null(BoardDocument.Check(doc));
    }

    [Fact]
    public void A_grid_has_limits()
    {
        var doc = Empty();
        var tooWide = new JsonArray(new JsonArray([.. Enumerable.Range(0, BoardStructured.MaxColumns + 1).Select(i => (JsonNode)$"{i}")]));
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("grid", X: 0, Y: 0, Cells: tooWide)]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("grid", X: 0, Y: 0, Cells: JsonNode.Parse("[]"))]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("grid", X: 0, Y: 0, Columns: [1, 1], Cells: JsonNode.Parse("""[["a"]]"""))]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("grid", X: 0, Y: 0, Valign: "top")]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("shape", X: 0, Y: 0, Cells: JsonNode.Parse("""[["a"]]"""))]).IsFailure);
    }

    [Fact]
    public void A_flip_card_has_two_sides_and_turns()
    {
        var doc = Empty();
        var id = BoardItems.Add(doc, [new NewBoardItem("card", X: 0, Y: 0, Text: JsonValue.Create("Question"), Back: JsonValue.Create("Answer"))]).Value![0];
        var item = Item(doc, id);
        Assert.Equal("yellow", (string)item["style"]!["backFill"]!);
        Assert.Null(item["flipped"]);
        Assert.Equal("Question\nback: Answer", BoardStructured.PlainText(item));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Flipped: true, BackFill: "green")]));
        Assert.True((bool)item["flipped"]!);
        Assert.Equal("green", (string)item["style"]!["backFill"]!);
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, BackFill: "neon")]));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Cells: JsonNode.Parse("""[["a"]]"""))]));
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Back: JsonValue.Create("x"))]).IsFailure);
    }
}
