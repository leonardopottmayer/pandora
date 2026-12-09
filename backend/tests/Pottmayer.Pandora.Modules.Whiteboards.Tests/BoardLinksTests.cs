using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Links and layers (Whiteboards 2 W5).</summary>
public sealed class BoardLinksTests
{
    private static string Doc(string extra, string board = "") =>
        $$"""{"version":1,"items":[{"id":"a","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,"text":[]{{extra}}}]{{board}}}""";

    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    private static JsonObject Item(JsonObject doc, string id) =>
        BoardDocument.Items(doc).OfType<JsonObject>().Single(i => (string?)i["id"] == id);

    [Theory]
    [InlineData(""","link":"https://example.com/a" """, false)]
    [InlineData(""","link":"mailto:me@example.com" """, false)]
    [InlineData(""","link":"item:gone" """, false)] // a whole save keeps a link to an item since deleted
    [InlineData(""","link":"javascript:alert(1)" """, true)]
    [InlineData(""","link":"item:" """, true)]
    [InlineData(""","link":"" """, true)]
    [InlineData(""","layer":"" """, true)]
    [InlineData(""","layer":"unknown" """, false)] // an unknown layer is the base layer
    public void Links_and_layers_are_checked_on_a_whole_save(string extra, bool fails) =>
        Assert.Equal(fails, BoardDocument.Parse(Doc(extra)).IsFailure);

    [Theory]
    [InlineData(""","board":{"layers":[{"id":"base","hidden":true},{"id":"l1","name":"Notes","locked":true}]}""", false)]
    [InlineData(""","board":{"layers":[{"id":"l1","name":"A"},{"id":"l1","name":"B"}]}""", true)]
    [InlineData(""","board":{"layers":[{"id":"l1"}]}""", true)]
    [InlineData(""","board":{"layers":[{"id":"l1","name":"A","hidden":"yes"}]}""", true)]
    [InlineData(""","board":{"layers":{}}""", true)]
    public void Layers_are_checked(string board, bool fails) =>
        Assert.Equal(fails, BoardDocument.Parse(Doc("", board)).IsFailure);

    [Fact]
    public void An_agent_links_items_of_the_same_call_and_to_urls()
    {
        var doc = Empty();
        var ids = BoardItems.Add(doc, [
            new NewBoardItem("shape", X: 0, Y: 0, Key: "a", Link: "item:b"),
            new NewBoardItem("frame", X: 500, Y: 0, Key: "b", Link: "https://example.com"),
        ]).Value!;
        Assert.Equal($"item:{ids[1]}", (string)Item(doc, ids[0])["link"]!);
        Assert.Equal("https://example.com", (string)Item(doc, ids[1])["link"]!);
        Assert.Null(BoardDocument.Check(doc));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(ids[0], Link: "")]));
        Assert.Null(Item(doc, ids[0])["link"]);
    }

    [Fact]
    public void An_agent_cannot_link_to_a_missing_item_a_bad_scheme_or_from_a_connector()
    {
        var doc = Empty();
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("shape", X: 0, Y: 0, Link: "item:nope")]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("shape", X: 0, Y: 0, Link: "ftp://x.y/z")]).IsFailure);
        var ids = BoardItems.Add(doc, [new NewBoardItem("shape", X: 0, Y: 0, Key: "s")]).Value!;
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("connector",
            From: new ConnectorEnd(Item: ids[0]), To: new ConnectorEnd(X: 300, Y: 0), Link: "https://example.com")]).IsFailure);
    }

    [Fact]
    public void Layers_are_set_and_items_on_a_dropped_layer_go_to_the_base()
    {
        var doc = Empty();
        Assert.Null(BoardStyle.SetBoard(doc, null, null, false, layers: [new BoardLayer("base", Locked: true), new BoardLayer("l1", "Notes", Hidden: true)]));
        var ids = BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Layer: "l1")]).Value!;
        Assert.Equal("l1", (string)Item(doc, ids[0])["layer"]!);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Layer: "l2")]).IsFailure);
        Assert.Null(BoardDocument.Check(doc));

        Assert.Null(BoardStyle.SetBoard(doc, null, null, false, layers: [new BoardLayer("base")]));
        Assert.Null(Item(doc, ids[0])["layer"]);

        Assert.NotNull(BoardStyle.SetBoard(doc, null, null, false, layers: [new BoardLayer("l3", " ")]));
        Assert.Null(BoardStyle.SetBoard(doc, null, null, false, layers: []));
        Assert.Null(doc["board"]);
    }

    [Fact]
    public void A_group_takes_no_link_or_layer()
    {
        var doc = Empty();
        var ids = BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Key: "s"), new NewBoardItem("group", Members: null)]).Value!;
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(ids[1], Link: "https://example.com")]));
    }
}
