using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Frames, groups, parents and aligning (spec Q4).</summary>
public sealed class BoardContainerTests
{
    private static string Doc(params string[] items) => $$"""{"version":1,"items":[{{string.Join(",", items)}}]}""";

    private static string Box(string id, double x, double y, string extra = "", double w = 100, double h = 100) =>
        $$"""{"id":"{{id}}","type":"sticky","x":{{x}},"y":{{y}},"w":{{w}},"h":{{h}},"rotation":0,"z":2{{extra}}}""";

    private static string Frame(string id = "f", string extra = "") =>
        $$"""{"id":"{{id}}","type":"frame","x":0,"y":0,"w":800,"h":600,"rotation":0,"z":1,"title":"Ideas"{{extra}}}""";

    private static string Group(string id = "g", string extra = "") => $$"""{"id":"{{id}}","type":"group","z":3{{extra}}}""";

    private static JsonObject Parsed(params string[] items)
    {
        var parsed = BoardDocument.Parse(Doc(items));
        Assert.False(parsed.IsFailure, parsed.IsFailure ? parsed.Errors[0].Message : null);
        return parsed.Value!;
    }

    private static JsonObject Item(JsonObject doc, string id) =>
        BoardDocument.Items(doc).OfType<JsonObject>().Single(i => BoardDocument.AsString(i["id"]) == id);

    private static double N(JsonNode? node) => BoardDocument.IsNumber(node, out var n) ? n : double.NaN;

    [Fact]
    public void Frames_and_groups_with_members_are_valid()
    {
        Parsed(Frame(), Group(extra: ""","parent":"f" """), Box("a", 10, 10, ""","parent":"g" """), Box("b", 900, 0));
    }

    [Theory]
    [InlineData(""","parent":"nope" """, "", "parent nope is not on the board")]
    [InlineData(""","parent":"b" """, "", "parent b is not a frame, a swimlane or a group")]
    [InlineData("", ""","parent":"g" """, "a frame has no parent")]
    [InlineData(""","parent":"g" """, ""","rotation":5""", "a frame is not rotated")]
    public void Bad_parents_and_frames_are_refused(string onA, string onFrame, string problem)
    {
        var frame = onFrame == ""","rotation":5"""
            ? Frame().Replace("\"rotation\":0", "\"rotation\":5")
            : Frame(extra: onFrame);
        var parsed = BoardDocument.Parse(Doc(frame, Group(), Box("a", 0, 0, onA), Box("b", 0, 0, ""","parent":"g" """)));
        Assert.True(parsed.IsFailure);
        Assert.Contains(problem, parsed.Errors[0].Message);
    }

    [Fact]
    public void An_empty_group_a_cycle_and_a_connector_in_a_frame_are_refused()
    {
        Assert.Contains("needs at least one member", BoardDocument.Parse(Doc(Group())).Errors[0].Message);
        Assert.Contains("cycle", BoardDocument.Parse(Doc(Group("g", ""","parent":"h" """), Group("h", ""","parent":"g" """))).Errors[0].Message);
        var connector = """{"id":"c","type":"connector","z":4,"from":{"x":0,"y":0},"to":{"x":5,"y":5},"parent":"f"}""";
        Assert.Contains("only be a group", BoardDocument.Parse(Doc(Frame(), connector)).Errors[0].Message);
    }

    [Fact]
    public void One_call_adds_a_frame_with_items_in_it_by_key()
    {
        var doc = Parsed();
        var added = BoardItems.Add(doc, [
            new NewBoardItem("frame", X: 0, Y: 0, Title: "Plan", Key: "f"),
            new NewBoardItem("group", Key: "g", Parent: "f"),
            new NewBoardItem("sticky", X: 20, Y: 20, Parent: "g"),
            new NewBoardItem("sticky", X: 240, Y: 20, Parent: "g"),
        ]);
        Assert.False(added.IsFailure);
        var ids = added.Value!;
        Assert.Null(BoardDocument.Check(doc));
        Assert.Equal("Plan", BoardDocument.AsString(Item(doc, ids[0])["title"]));
        Assert.Equal(ids[0], BoardDocument.AsString(Item(doc, ids[1])["parent"]));
        Assert.Equal(ids[1], BoardDocument.AsString(Item(doc, ids[2])["parent"]));
        Assert.Null(Item(doc, ids[1])["x"]);
    }

    [Fact]
    public void A_new_group_takes_items_already_on_the_board()
    {
        var doc = Parsed(Box("a", 0, 0), Box("b", 200, 0));
        var id = BoardItems.Add(doc, [new NewBoardItem("group", Members: ["a", "b"])]).Value!.Single();
        Assert.Null(BoardDocument.Check(doc));
        Assert.Equal(id, BoardDocument.AsString(Item(doc, "b")["parent"]));
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("group", Members: ["nope"])]).IsFailure);
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Members: ["a"])]).IsFailure);
    }

    [Fact]
    public void A_group_takes_no_box_and_a_sticky_no_title()
    {
        Assert.True(BoardItems.Add(Parsed(), [new NewBoardItem("group", X: 1)]).IsFailure);
        Assert.True(BoardItems.Add(Parsed(), [new NewBoardItem("sticky", X: 1, Y: 1, Title: "t")]).IsFailure);
    }

    [Fact]
    public void Moving_a_frame_moves_what_it_holds_and_parent_moves_in_and_out()
    {
        var connector = """{"id":"c","type":"connector","z":4,"from":{"x":0,"y":0},"to":{"item":"a"},"parent":"g"}""";
        var doc = Parsed(Frame(), Group(extra: ""","parent":"f" """), Box("a", 10, 20, ""","parent":"g" """), Box("b", 900, 0), connector);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("f", X: 100, Y: 50, Title: "Moved")]));
        Assert.Equal(110, N(Item(doc, "a")["x"]));
        Assert.Equal(70, N(Item(doc, "a")["y"]));
        Assert.Equal(100, N(Item(doc, "c")["from"]!["x"]));
        Assert.Equal(900, N(Item(doc, "b")["x"]));
        Assert.Equal("Moved", BoardDocument.AsString(Item(doc, "f")["title"]));

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("b", Parent: "f")]));
        Assert.Equal("f", BoardDocument.AsString(Item(doc, "b")["parent"]));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange("b", Parent: "")]));
        Assert.Null(Item(doc, "b")["parent"]);
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange("g", X: 5)]));
    }

    [Fact]
    public void Deleting_a_frame_deletes_its_contents_their_connectors_and_emptied_groups()
    {
        var outside = """{"id":"c","type":"connector","z":4,"from":{"item":"a"},"to":{"item":"b"}}""";
        var doc = Parsed(Frame(), Group(extra: ""","parent":"f" """), Box("a", 10, 20, ""","parent":"g" """), Box("b", 900, 0),
            Group("h"), Box("d", 0, 900, ""","parent":"h" """));
        BoardDocument.Items(doc).Add(JsonNode.Parse(outside));

        var gone = BoardItems.Delete(doc, ["f", "d"]).Value!;
        Assert.Equal(["a", "c", "d", "f", "g", "h"], gone.Order().ToArray());
        Assert.Equal("b", Assert.Single(BoardDocument.Items(doc).OfType<JsonObject>(), _ => true)["id"]!.ToString());
    }

    [Fact]
    public void Aligning_lines_items_up_and_distributing_spaces_them()
    {
        var doc = Parsed(Box("a", 0, 0), Box("b", 300, 40, w: 50), Box("c", 1000, 80));
        Assert.Null(BoardAlign.Align(doc, ["a", "b", "c"], "right"));
        Assert.Equal(1000, N(Item(doc, "a")["x"]));
        Assert.Equal(1050, N(Item(doc, "b")["x"]));

        doc = Parsed(Box("a", 0, 0), Box("b", 120, 0, w: 50), Box("c", 1000, 0));
        Assert.Null(BoardAlign.Align(doc, ["c", "a", "b"], "distribute-horizontally"));
        // 1100 wide, 250 used: gaps of 425.
        Assert.Equal(525, N(Item(doc, "b")["x"]));
        Assert.Equal(1000, N(Item(doc, "c")["x"]));

        // Turned a quarter, a 200x100 box at (300, 300) takes 100x200 from y 250: its top meets 0 at y 50.
        var turned = """{"id":"b","type":"shape","x":300,"y":300,"w":200,"h":100,"rotation":90,"z":2}""";
        doc = Parsed(Box("a", 0, 0), turned);
        Assert.Null(BoardAlign.Align(doc, ["a", "b"], "top"));
        Assert.Equal(50, N(Item(doc, "b")["y"]), 6);
    }

    [Fact]
    public void Aligning_a_frame_moves_its_contents_and_refuses_bad_lists()
    {
        var doc = Parsed(Frame(), Box("a", 10, 10, ""","parent":"f" """), Box("b", 0, 1000));
        Assert.Null(BoardAlign.Align(doc, ["f", "b"], "bottom"));
        // The frame's bottom (600) meets b's (1100): it and what it holds go down 500.
        Assert.Equal(500, N(Item(doc, "f")["y"]));
        Assert.Equal(510, N(Item(doc, "a")["y"]));

        Assert.NotNull(BoardAlign.Align(doc, ["f", "a"], "left"));
        Assert.NotNull(BoardAlign.Align(doc, ["b"], "left"));
        Assert.NotNull(BoardAlign.Align(doc, ["f", "b"], "sideways"));
        Assert.NotNull(BoardAlign.Align(doc, ["f", "b"], "distribute-vertically"));
    }
}
