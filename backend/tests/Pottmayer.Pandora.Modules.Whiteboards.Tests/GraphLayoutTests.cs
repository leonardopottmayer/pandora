using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Xunit;

namespace Pottmayer.Pandora.Modules.Whiteboards.Tests;

public class GraphLayoutTests
{
    private static GraphLayout.Output Chain(FlowDirection direction, bool cluster = false) => GraphLayout.Run(new(
        [("a", 160, 80, null), ("b", 160, 80, cluster ? "g" : null), ("c", 160, 80, cluster ? "g" : null)],
        [("a", "b"), ("b", "c")],
        cluster ? [("g", null)] : [],
        direction));

    [Theory]
    [InlineData(FlowDirection.Down)]
    [InlineData(FlowDirection.Up)]
    [InlineData(FlowDirection.Right)]
    [InlineData(FlowDirection.Left)]
    public void A_chain_flows_the_way_asked(FlowDirection direction)
    {
        var n = Chain(direction).Nodes;
        Func<Box, double> along = direction is FlowDirection.Down or FlowDirection.Up ? b => b.Y : b => b.X;
        var sign = direction is FlowDirection.Down or FlowDirection.Right ? 1 : -1;
        Assert.True(sign * (along(n["b"]) - along(n["a"])) > 0);
        Assert.True(sign * (along(n["c"]) - along(n["b"])) > 0);
        Assert.All(n.Values, b => Assert.Equal((160, 80), (b.W, b.H)));
        Assert.Equal(0, n.Values.Min(b => b.X));
        Assert.Equal(0, n.Values.Min(b => b.Y));
    }

    [Theory]
    [InlineData(FlowDirection.Down)]
    [InlineData(FlowDirection.Right)]
    public void A_cluster_wraps_its_nodes_with_room_for_a_title(FlowDirection direction)
    {
        var result = Chain(direction, cluster: true);
        var g = result.Clusters["g"];
        foreach (var id in new[] { "b", "c" })
        {
            var b = result.Nodes[id];
            Assert.True(b.X >= g.X && b.Y >= g.Y + GraphLayout.ClusterTitle - 1 && b.X + b.W <= g.X + g.W && b.Y + b.H <= g.Y + g.H, $"{id} {b} in {g}");
        }

        var a = result.Nodes["a"];
        Assert.False(a.X < g.X + g.W && a.X + a.W > g.X && a.Y < g.Y + g.H && a.Y + a.H > g.Y, $"a {a} overlaps {g}");
    }
}
