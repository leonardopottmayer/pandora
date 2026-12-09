using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Images and pen strokes (spec Q5).</summary>
public sealed class BoardMediaTests
{
    private static string Doc(params string[] items) => $$"""{"version":1,"items":[{{string.Join(",", items)}}]}""";

    private static string Image(string extra = ""","image":"img-1","name":"a.png" """) =>
        $$"""{"id":"i","type":"image","x":0,"y":0,"w":400,"h":300,"rotation":0,"z":1{{extra}}}""";

    private static string Pen(string points = "[0,0,1,1]", string extra = "") =>
        $$"""{"id":"p","type":"pen","x":0,"y":0,"w":100,"h":50,"rotation":0,"z":2,"points":{{points}}{{extra}}}""";

    [Fact]
    public void Images_and_strokes_are_valid() =>
        Assert.False(BoardDocument.Parse(Doc(Image(), Pen(extra: ""","style":{"stroke":"blue","strokeWidth":"l"}"""))).IsFailure);

    [Theory]
    [InlineData("[0,0,1]")]
    [InlineData("[0,0]")]
    [InlineData("[0,0,1,1.5]")]
    [InlineData("[0,0,1,\"x\"]")]
    [InlineData("\"nope\"")]
    public void Bad_points_are_refused(string points) => Assert.True(BoardDocument.Parse(Doc(Pen(points))).IsFailure);

    [Fact]
    public void An_image_needs_its_id() => Assert.True(BoardDocument.Parse(Doc(Image(""))).IsFailure);

    [Fact]
    public void Add_fits_an_image_and_keeps_proportions()
    {
        var doc = BoardDocument.Parse(BoardDocument.Empty).Value!;
        var images = new Dictionary<string, BoardImageInfo> { ["a"] = new("a.png", 2000, 1000) };
        var ids = BoardItems.Add(doc, [new NewBoardItem("image", X: 0, Y: 0, Image: "a"), new NewBoardItem("image", X: 0, Y: 0, W: 100, Image: "a")], images).Value!;
        var items = BoardDocument.Items(doc).OfType<JsonObject>().ToList();
        Assert.Equal(2, ids.Count);
        Assert.Equal((800d, 400d), ((double)items[0]["w"]!, (double)items[0]["h"]!));
        Assert.Equal("a.png", (string)items[0]["name"]!);
        Assert.Equal(50d, (double)items[1]["h"]!);
        Assert.Null(BoardDocument.Check(doc));
    }

    [Fact]
    public void Add_refuses_an_image_that_is_not_the_users() =>
        Assert.True(BoardItems.Add(BoardDocument.Parse(BoardDocument.Empty).Value!, [new NewBoardItem("image", X: 0, Y: 0, Image: "b")], new Dictionary<string, BoardImageInfo>()).IsFailure);

    [Fact]
    public void Add_and_update_a_stroke()
    {
        var doc = BoardDocument.Parse(BoardDocument.Empty).Value!;
        var id = BoardItems.Add(doc, [new NewBoardItem("pen", X: 0, Y: 0, W: 10, H: 10, Points: [0, 0, 0.5, 1], Stroke: "red")]).Value!.Single();
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Points: [0, 0, 1, 1], StrokeWidth: "l")]));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Points: [0, 2])]));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Text: "hi")]));
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("pen", X: 0, Y: 0, W: 10, H: 10)]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Points: [0, 0, 1, 1])]).IsFailure);
        Assert.Null(BoardDocument.Check(doc));
    }
}
