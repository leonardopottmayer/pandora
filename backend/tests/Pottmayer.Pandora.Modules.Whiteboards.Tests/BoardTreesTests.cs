using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Mind maps and trees (Whiteboards 2 W3). The layout cases are the same as the engine's (<c>w3.test.ts</c>).</summary>
public sealed class BoardTreesTests
{
    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    private static string Node(string id, double x, double y, string extra = "") =>
        $$"""{"id":"{{id}}","type":"shape","x":{{x}},"y":{{y}},"w":100,"h":40,"rotation":0,"z":1{{extra}}}""";

    /// <summary>A root R, its children A and B, and A's child A1, all 100 × 40.</summary>
    private static JsonObject Tree(string layout, double ax, double ay, double bx, double by, string aExtra = "") =>
        BoardDocument.Parse($$"""{"version":1,"items":[{{Node("r", 0, 0, $",\"treeLayout\":\"{layout}\"")}},{{Node("a", ax, ay, ",\"treeParent\":\"r\"" + aExtra)}},{{Node("b", bx, by, ",\"treeParent\":\"r\"")}},{{Node("a1", 0, 0, ",\"treeParent\":\"a\"")}}]}""").Value!;

    private static (double X, double Y) At(JsonObject doc, string id)
    {
        var item = BoardDocument.Items(doc).OfType<JsonObject>().Single(i => BoardDocument.AsString(i["id"]) == id);
        BoardDocument.IsNumber(item["x"], out var x);
        BoardDocument.IsNumber(item["y"], out var y);
        return (x, y);
    }

    [Theory]
    [InlineData("right", 0, 0, 0, 100, 180, -30, 180, 30, 360, -30)]
    [InlineData("down", 0, 0, 200, 0, -60, 100, 60, 100, -60, 200)]
    [InlineData("both", 200, 0, -200, 0, 180, 0, -180, 0, 360, 0)]
    public void The_layout_places_every_node_from_the_root(
        string layout, double ax, double ay, double bx, double by, double aX, double aY, double bX, double bY, double a1X, double a1Y)
    {
        var doc = Tree(layout, ax, ay, bx, by);
        BoardTrees.Layout(doc);
        Assert.Equal((0, 0), At(doc, "r"));
        Assert.Equal((aX, aY), At(doc, "a"));
        Assert.Equal((bX, bY), At(doc, "b"));
        Assert.Equal((a1X, a1Y), At(doc, "a1"));
    }

    [Fact]
    public void Siblings_keep_their_order_and_a_collapsed_node_hides_its_subtree_from_the_layout()
    {
        var doc = Tree("right", 0, 100, 0, 0, ",\"collapsed\":true");
        BoardTrees.Layout(doc);
        Assert.Equal((180, -30), At(doc, "b"));
        Assert.Equal((180, 30), At(doc, "a"));
        Assert.Equal((0, 0), At(doc, "a1"));
    }

    [Theory]
    [InlineData(""","treeParent":"nope" """)]
    [InlineData(""","treeParent":"r","treeLayout":"right" """)]
    [InlineData(""","treeLayout":"radial" """)]
    [InlineData(""","collapsed":"yes" """)]
    public void The_tree_fields_are_checked(string extra) =>
        Assert.True(BoardDocument.Parse($$"""{"version":1,"items":[{{Node("r", 0, 0)}},{{Node("a", 0, 0, extra)}}]}""").IsFailure);

    [Fact]
    public void A_cycle_or_a_frame_as_node_is_refused()
    {
        Assert.True(BoardDocument.Parse($$"""{"version":1,"items":[{{Node("a", 0, 0, ",\"treeParent\":\"b\"")}},{{Node("b", 0, 0, ",\"treeParent\":\"a\"")}}]}""").IsFailure);
        Assert.True(BoardDocument.Parse($$"""{"version":1,"items":[{{Node("r", 0, 0)}},{"id":"f","type":"frame","x":0,"y":0,"w":100,"h":100,"rotation":0,"z":0,"title":"F","treeParent":"r"}]}""").IsFailure);
        var doc = Tree("right", 0, 0, 0, 100);
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange("r", TreeParent: "a1")]));
    }

    [Fact]
    public void Deleting_a_node_deletes_its_subtree_and_lays_the_rest_out_again()
    {
        var doc = Tree("right", 0, 0, 0, 100);
        BoardTrees.Layout(doc);
        var gone = BoardItems.Delete(doc, ["a"]).Value!;
        Assert.Equal(["a", "a1"], gone.Order());
        Assert.Equal((180, 0), At(doc, "b"));
    }

    [Fact]
    public void An_agent_adds_a_mind_map_in_one_call_with_shapes_and_branch_colors()
    {
        var doc = Empty();
        var ids = BoardItems.Add(doc, [
            new NewBoardItem("shape", Shape: "mindmap.root", X: 0, Y: 0, Text: JsonValue.Create("Plan"), Key: "root"),
            new NewBoardItem("shape", Text: JsonValue.Create("One"), TreeParent: "root", Key: "one"),
            new NewBoardItem("shape", Text: JsonValue.Create("Two"), TreeParent: "root"),
            new NewBoardItem("shape", Text: JsonValue.Create("One.1"), TreeParent: "one"),
        ]).Value!;
        var items = BoardDocument.Items(doc).OfType<JsonObject>().ToDictionary(i => BoardDocument.AsString(i["id"])!);
        var (root, one, two, sub) = (items[ids[0]], items[ids[1]], items[ids[2]], items[ids[3]]);
        Assert.Equal("right", BoardDocument.AsString(root["treeLayout"]));
        Assert.Equal("mindmap.topic", BoardDocument.AsString(one["shape"]));
        Assert.Equal("mindmap.subtopic", BoardDocument.AsString(sub["shape"]));
        Assert.Equal("blue", BoardDocument.AsString(one["style"]!["stroke"]));
        Assert.Equal("green", BoardDocument.AsString(two["style"]!["stroke"]));
        Assert.Equal("blue", BoardDocument.AsString(sub["style"]!["stroke"]));
        Assert.True(At(doc, ids[1]).Y < At(doc, ids[2]).Y);
        Assert.Equal(200 + 80, At(doc, ids[1]).X);
        Assert.Null(BoardDocument.Check(doc));
    }

    [Fact]
    public void A_node_moves_under_another_and_out_of_its_tree()
    {
        var doc = Tree("right", 0, 0, 0, 100);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("b", TreeParent: "a")]));
        Assert.Equal((360, 30), At(doc, "b"));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("b", TreeParent: "", X: 1000, Y: 0)]));
        Assert.Equal((1000, 0), At(doc, "b"));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("r", Collapsed: true)]));
        Assert.True(BoardDocument.Items(doc).OfType<JsonObject>().First()["collapsed"]!.GetValue<bool>());
    }

    [Fact]
    public void Turning_a_tree_to_both_splits_the_root_children()
    {
        var doc = Tree("right", 0, 0, 0, 100);
        BoardTrees.Layout(doc);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("r", TreeLayout: "both")]));
        Assert.Equal((180, 0), At(doc, "a"));
        Assert.Equal((-180, 0), At(doc, "b"));
        Assert.Equal((360, 0), At(doc, "a1"));
    }
}
