using System.Globalization;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Icons and logos (W4 D1, D4, D5) and the templates that use them.</summary>
public sealed class BoardIconsTests
{
    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    private static JsonObject Item(JsonObject doc, string id) =>
        BoardDocument.Items(doc).OfType<JsonObject>().Single(i => BoardDocument.AsString(i["id"]) == id);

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
    public void A_general_icon_is_square_and_takes_its_stroke()
    {
        var doc = Empty();
        var item = Item(doc, AddOne(doc, new NewBoardItem("icon", Icon: "lucide:server", X: 10, Y: 20, Text: "API")));
        Assert.Equal((64d, 64d), ((double)item["w"]!, (double)item["h"]!));
        Assert.Equal("black", BoardDocument.AsString(item["style"]!["stroke"]));
        Assert.Null(item["style"]!["fill"]);
        Assert.Equal("API", BoardText.PlainText(item["text"]));
        Assert.Null(BoardDocument.Check(doc));

        var big = Item(doc, AddOne(doc, new NewBoardItem("icon", Icon: "lucide:user", X: 0, Y: 0, H: 96, Stroke: "blue")));
        Assert.Equal((96d, 96d), ((double)big["w"]!, (double)big["h"]!));
        Assert.Equal("blue", BoardDocument.AsString(big["style"]!["stroke"]));
    }

    [Fact]
    public void A_logo_gets_its_brand_color()
    {
        var doc = Empty();
        var item = Item(doc, AddOne(doc, new NewBoardItem("icon", Icon: "simple:postgresql", X: 0, Y: 0)));
        Assert.Equal("#4169E1", BoardDocument.AsString(item["style"]!["fill"]));
        Assert.Null(item["style"]!["stroke"]);
        var gray = Item(doc, AddOne(doc, new NewBoardItem("icon", Icon: "simple:redis", X: 0, Y: 0, Fill: "gray")));
        Assert.Equal("gray", BoardDocument.AsString(gray["style"]!["fill"]));
    }

    [Theory]
    [InlineData("lucide:servr", "lucide:server")]
    [InlineData("simple:postgres", "simple:postgresql")]
    [InlineData("postgresql", "simple:postgresql")]
    public void An_unknown_name_fails_with_close_ones(string icon, string close)
    {
        var message = Problem(Empty(), new NewBoardItem("icon", Icon: icon, X: 0, Y: 0));
        Assert.Contains(close, message);
    }

    [Fact]
    public void What_an_icon_does_not_take_is_refused()
    {
        var doc = Empty();
        Assert.Contains("square", Problem(doc, new NewBoardItem("icon", Icon: "lucide:server", X: 0, Y: 0, W: 64, H: 32)));
        Assert.Contains("fill", Problem(doc, new NewBoardItem("icon", Icon: "simple:docker", X: 0, Y: 0, Stroke: "red")));
        Assert.Contains("stroke", Problem(doc, new NewBoardItem("icon", Icon: "lucide:server", X: 0, Y: 0, Fill: "red")));
        Assert.Contains("icon", Problem(doc, new NewBoardItem("icon", X: 0, Y: 0)));
        Problem(doc, new NewBoardItem("icon", Icon: "lucide:server", X: 0, Y: 0, Shape: "basic.rectangle"));
        Problem(doc, new NewBoardItem("shape", Icon: "lucide:server", X: 0, Y: 0));
    }

    [Fact]
    public void Update_keeps_it_square_and_swaps_the_icon_and_its_color()
    {
        var doc = Empty();
        var id = AddOne(doc, new NewBoardItem("icon", Icon: "simple:postgresql", X: 0, Y: 0));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, W: 120)]));
        Assert.Equal((120d, 120d), ((double)Item(doc, id)["w"]!, (double)Item(doc, id)["h"]!));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Icon: "simple:redis")]));
        Assert.Equal("#FF4438", BoardDocument.AsString(Item(doc, id)["style"]!["fill"]));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Icon: "lucide:database")]));
        var style = Item(doc, id)["style"]!;
        Assert.Equal(("black", null), (BoardDocument.AsString(style["stroke"]), style["fill"]));

        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Icon: "lucide:nope-nope")]));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Fill: "red")]));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Valign: "top")]));
        var shape = AddOne(doc, new NewBoardItem("shape", X: 0, Y: 0));
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(shape, Icon: "lucide:server")]));
    }

    [Theory]
    [InlineData("\"lucide:server\"", false)]
    [InlineData("\"lucide:no-longer-in-the-set\"", false)]
    [InlineData("\"other:server\"", true)]
    [InlineData("\"lucide:\"", true)]
    [InlineData("3", true)]
    public void A_whole_save_checks_the_form_not_the_name(string icon, bool fails)
    {
        var json = $$"""{"version":1,"items":[{"id":"a","type":"icon","x":0,"y":0,"w":64,"h":64,"rotation":0,"z":1,"icon":{{icon}}}]}""";
        Assert.Equal(fails, BoardDocument.Parse(json).IsFailure);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("pt-BR")]
    public void Every_template_makes_a_valid_board_of_known_shapes_and_icons(string language)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(language);
        try
        {
            foreach (var id in BuiltInTemplates.Ids)
            {
                var doc = BuiltInTemplates.Document(id);
                Assert.Null(BoardDocument.Check(doc));
                foreach (var item in BoardDocument.Items(doc).OfType<JsonObject>())
                {
                    if (BoardDocument.AsString(item["shape"]) is { } shape) Assert.True(ShapeCatalog.Find(shape) is not null, $"{id}: {shape}");
                    if (BoardDocument.AsString(item["icon"]) is { } icon) Assert.True(BoardIcons.CheckName(icon) is null, $"{id}: {icon}");
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
