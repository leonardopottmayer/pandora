using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Free text, the lock, the new styles and the board's settings (Whiteboards 2 W1).</summary>
public sealed class BoardStyleTests
{
    private static string Doc(string item, string board = "") =>
        $$"""{"version":1,"items":[{{item}}]{{board}}}""";

    private static string Sticky(string extra) =>
        $$"""{"id":"a","type":"sticky","x":0,"y":0,"w":200,"h":200,"rotation":0,"z":1,"text":[]{{extra}}}""";

    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    [Theory]
    [InlineData(""","locked":true,"style":{"fill":"yellow","fillOpacity":0.5,"valign":"top","font":"hand","fontSize":"auto"}""")]
    [InlineData(""","style":{"fontSize":"xl","valign":"bottom","font":"mono"}""")]
    public void Good_styles_pass(string extra) => Assert.False(BoardDocument.Parse(Doc(Sticky(extra))).IsFailure);

    [Theory]
    [InlineData(""","locked":"yes" """)]
    [InlineData(""","style":{"fillOpacity":0}""")]
    [InlineData(""","style":{"fillOpacity":1.5}""")]
    [InlineData(""","style":{"valign":"center"}""")]
    [InlineData(""","style":{"font":"comic"}""")]
    [InlineData(""","style":{"fontSize":"huge"}""")]
    public void Bad_styles_are_refused(string extra) => Assert.True(BoardDocument.Parse(Doc(Sticky(extra))).IsFailure);

    [Theory]
    [InlineData(""","board":{"background":"blue","view":{"x":0,"y":-10,"w":800,"h":600}}""", false)]
    [InlineData(""","board":{"background":"none"}""", false)]
    [InlineData(""","board":{"background":"#12345"}""", true)]
    [InlineData(""","board":{"view":{"x":0,"y":0,"w":0,"h":600}}""", true)]
    [InlineData(""","board":[]""", true)]
    public void Board_settings_are_checked(string board, bool fails) =>
        Assert.Equal(fails, BoardDocument.Parse(Doc(Sticky(""), board)).IsFailure);

    [Fact]
    public void New_sticky_notes_fit_their_text_and_text_items_have_no_fill()
    {
        var doc = Empty();
        BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0), new NewBoardItem("text", X: 0, Y: 300, Text: "one\ntwo")]);
        var items = BoardDocument.Items(doc).OfType<JsonObject>().ToList();
        Assert.Equal("auto", (string)items[0]["style"]!["fontSize"]!);
        Assert.Equal("none", (string)items[1]["style"]!["fill"]!);
        Assert.Equal(240d, (double)items[1]["w"]!);
        Assert.Null(items[1]["shape"]);
        Assert.Null(BoardDocument.Check(doc));
    }

    [Fact]
    public void A_text_item_takes_no_shape_or_stroke() =>
        Assert.True(BoardItems.Add(Empty(), [new NewBoardItem("text", X: 0, Y: 0, Stroke: "red")]).IsFailure);

    [Fact]
    public void Lock_and_styles_are_set_and_cleared()
    {
        var doc = Empty();
        var id = BoardItems.Add(doc, [new NewBoardItem("shape", X: 0, Y: 0, Locked: true, FillOpacity: 0.4, Valign: "bottom", Font: "serif")]).Value!.Single();
        var item = BoardDocument.Items(doc)[0]!.AsObject();
        Assert.True((bool)item["locked"]!);
        Assert.Equal(0.4, (double)item["style"]!["fillOpacity"]!);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Locked: false, FontSize: "xl")]));
        Assert.Null(item["locked"]);
        Assert.Equal("xl", (string)item["style"]!["fontSize"]!);
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, FillOpacity: 0)]));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Valign: "center")]));
    }

    [Fact]
    public void Text_styles_are_only_for_items_with_text()
    {
        var doc = Empty();
        var ids = BoardItems.Add(doc, [new NewBoardItem("frame", X: 0, Y: 0), new NewBoardItem("sticky", X: 0, Y: 0)]).Value!;
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(ids[0], Font: "mono")]));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(ids[0], FillOpacity: 0.5, Locked: true)]));
        var connector = BoardItems.Add(doc, [new NewBoardItem("connector", From: new ConnectorEnd(ids[0]), To: new ConnectorEnd(ids[1]))]).Value!.Single();
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(connector, FillOpacity: 0.5)]));
    }

    [Fact]
    public void Board_settings_are_set_and_cleared()
    {
        var doc = Empty();
        Assert.Null(BoardStyle.SetBoard(doc, "blue", new BoardView(0, 0, 1000, 800), false));
        Assert.Equal("blue", (string)doc["board"]!["background"]!);
        Assert.Null(BoardStyle.SetBoard(doc, null, null, true));
        Assert.Null(doc["board"]!["view"]);
        Assert.NotNull(BoardStyle.SetBoard(doc, "nope", null, false));
    }
}
