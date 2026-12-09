using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

/// <summary>Bent connectors and line jumps (Whiteboards 2 W2).</summary>
public sealed class BoardWaypointsTests
{
    private static JsonObject Empty() => BoardDocument.Parse(BoardDocument.Empty).Value!;

    private static string Doc(string extra, string board = "") =>
        $$"""{"version":1,"items":[{"id":"c","type":"connector","z":1,"from":{"x":0,"y":0},"to":{"x":100,"y":0}{{extra}}}]{{board}}}""";

    [Theory]
    [InlineData(""","waypoints":[50,40]""", false)]
    [InlineData(""","waypoints":[50,40,60]""", true)]
    [InlineData(""","waypoints":[]""", true)]
    [InlineData(""","waypoints":"50,40" """, true)]
    [InlineData(""","waypoints":[50,"a"]""", true)]
    public void Waypoints_are_checked(string extra, bool fails) => Assert.Equal(fails, BoardDocument.Parse(Doc(extra)).IsFailure);

    [Fact]
    public void At_most_fifty_bends() =>
        Assert.True(BoardItems.Add(Empty(), [Connector([.. Enumerable.Range(0, 102).Select(i => (double)i)])]).IsFailure);

    [Theory]
    [InlineData(""","board":{"lineJumps":true}""", false)]
    [InlineData(""","board":{"lineJumps":"on"}""", true)]
    public void Line_jumps_are_a_boolean(string board, bool fails) => Assert.Equal(fails, BoardDocument.Parse(Doc("", board)).IsFailure);

    [Fact]
    public void Waypoints_are_only_for_connectors()
    {
        var doc = Empty();
        Assert.True(BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0, Waypoints: [1, 2])]).IsFailure);
        var id = BoardItems.Add(doc, [new NewBoardItem("sticky", X: 0, Y: 0)]).Value!.Single();
        Assert.NotNull(BoardItems.Update(doc, [new BoardItemChange(id, Waypoints: [1, 2])]));
    }

    [Fact]
    public void Waypoints_are_set_cleared_and_dropped_with_a_new_routing()
    {
        var doc = Empty();
        var id = BoardItems.Add(doc, [Connector([50, 40, 60, 80])]).Value!.Single();
        var item = BoardDocument.Items(doc).OfType<JsonObject>().Single();
        Assert.Equal(4, item["waypoints"]!.AsArray().Count);

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Routing: "elbow", Waypoints: [10, 10])]));
        Assert.Equal(2, item["waypoints"]!.AsArray().Count);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Routing: "elbow")]));
        Assert.NotNull(item["waypoints"]);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Routing: "curved")]));
        Assert.Null(item["waypoints"]);

        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Waypoints: [5, 5])]));
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(id, Waypoints: [])]));
        Assert.Null(item["waypoints"]);
        Assert.Null(BoardDocument.Check(doc));
    }

    [Fact]
    public void Moving_a_frame_moves_the_bends_of_a_connector_in_it()
    {
        var doc = Empty();
        var frame = BoardItems.Add(doc, [new NewBoardItem("frame", X: 0, Y: 0)]).Value!.Single();
        BoardItems.Add(doc, [Connector([50, 40]) with { Parent = frame }]);
        Assert.Null(BoardItems.Update(doc, [new BoardItemChange(frame, X: 100, Y: 10)]));
        var connector = BoardDocument.Items(doc).OfType<JsonObject>().Single(BoardConnectors.IsConnector);
        Assert.Equal([150d, 50d], connector["waypoints"]!.AsArray().Select(n => (double)n!));
    }

    [Fact]
    public void Line_jumps_are_set_and_cleared()
    {
        var doc = Empty();
        Assert.Null(BoardStyle.SetBoard(doc, null, null, false, lineJumps: true));
        Assert.True((bool)doc["board"]!["lineJumps"]!);
        Assert.Null(BoardStyle.SetBoard(doc, null, null, false, lineJumps: false));
        Assert.Null(doc["board"]);
    }

    private static NewBoardItem Connector(IReadOnlyList<double> waypoints) =>
        new("connector", From: new ConnectorEnd(X: 0, Y: 0), To: new ConnectorEnd(X: 100, Y: 0), Waypoints: waypoints);
}
