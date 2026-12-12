using Microsoft.Msagl.Core.Geometry;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using Microsoft.Msagl.Miscellaneous;
using MsaglNode = Microsoft.Msagl.Core.Layout.Node;
using MsaglEdge = Microsoft.Msagl.Core.Layout.Edge;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>Which way a layered diagram flows: from its sources to its sinks.</summary>
public enum FlowDirection { Down, Up, Right, Left }

/// <summary>A box placed by the layout, top-left corner, y down, in board units.</summary>
public readonly record struct Box(double X, double Y, double W, double H);

/// <summary>
/// Places the boxes of a graph in layers (MSAGL's Sugiyama layout): the edges flow one way, crossings are few. A node
/// may sit in a cluster (a subgraph), clusters in clusters; a cluster's box wraps its content with room for a title.
/// Edges are only used to place the nodes; the board draws its own connectors.
/// </summary>
public static class GraphLayout
{
    public const double ClusterTitle = 44;
    private const double Margin = 24;

    public sealed record Input(
        IReadOnlyList<(string Id, double W, double H, string? Cluster)> Nodes,
        IReadOnlyList<(string From, string To)> Edges,
        IReadOnlyList<(string Id, string? Parent)> Clusters,
        FlowDirection Direction);

    public sealed record Output(IReadOnlyDictionary<string, Box> Nodes, IReadOnlyDictionary<string, Box> Clusters);

    public static Output Run(Input input)
    {
        var graph = new GeometryGraph();
        var nodes = new Dictionary<string, MsaglNode>(StringComparer.Ordinal);
        // The layout runs top to bottom; Left and Right turn the sizes it sees, and the result back.
        var sideways = input.Direction is FlowDirection.Right or FlowDirection.Left;
        foreach (var (id, w, h, _) in input.Nodes)
        {
            var (lw, lh) = sideways ? (h, w) : (w, h);
            var node = new MsaglNode(CurveFactory.CreateRectangle(lw, lh, new Point()), id);
            nodes[id] = node;
            graph.Nodes.Add(node);
        }

        foreach (var (from, to) in input.Edges)
            if (nodes.TryGetValue(from, out var a) && nodes.TryGetValue(to, out var b) && a != b)
                graph.Edges.Add(new MsaglEdge(a, b));

        // MSAGL looks every cluster up by its UserData, the root one too.
        graph.RootCluster.UserData = "";
        var clusters = new Dictionary<string, Cluster>(StringComparer.Ordinal);
        foreach (var (id, _) in input.Clusters)
            clusters[id] = new Cluster { UserData = id, RectangularBoundary = Boundary(sideways) };
        foreach (var (id, parent) in input.Clusters)
            (parent is not null && clusters.TryGetValue(parent, out var p) ? p : graph.RootCluster).AddChild(clusters[id]);
        foreach (var (id, _, _, cluster) in input.Nodes)
            (cluster is not null && clusters.TryGetValue(cluster, out var c) ? c : graph.RootCluster).AddChild(nodes[id]);
        foreach (var cluster in clusters.Values)
            cluster.BoundaryCurve = CurveFactory.CreateRectangle(Margin * 2, Margin * 2, new Point());

        var settings = new SugiyamaLayoutSettings { NodeSeparation = 60, LayerSeparation = 80, ClusterMargin = Margin };
        LayoutHelpers.CalculateLayout(graph, settings, null, null);

        // MSAGL's y goes up and its first layer is at the top: flip y, then turn and mirror for the direction.
        Point Turn(Point p) => input.Direction switch
        {
            FlowDirection.Down => new Point(p.X, -p.Y),
            FlowDirection.Up => new Point(p.X, p.Y),
            FlowDirection.Right => new Point(-p.Y, p.X),
            _ => new Point(p.Y, p.X),
        };
        Box BoxOf(Rectangle r)
        {
            var a = Turn(r.LeftBottom);
            var b = Turn(r.RightTop);
            return new Box(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        var placed = nodes.ToDictionary(n => n.Key, n => BoxOf(n.Value.BoundingBox), StringComparer.Ordinal);
        var areas = clusters.ToDictionary(c => c.Key, c => BoxOf(c.Value.BoundingBox), StringComparer.Ordinal);
        var all = placed.Values.Concat(areas.Values).ToList();
        if (all.Count == 0) return new Output(placed, areas);
        var (x0, y0) = (all.Min(b => b.X), all.Min(b => b.Y));
        Box Shift(Box b) => new(Math.Round(b.X - x0), Math.Round(b.Y - y0), Math.Round(b.W), Math.Round(b.H));
        return new Output(
            placed.ToDictionary(p => p.Key, p => Shift(p.Value), StringComparer.Ordinal),
            areas.ToDictionary(p => p.Key, p => Shift(p.Value), StringComparer.Ordinal));
    }

    /// <summary>A cluster's margins, with room for its title along the board's top edge once turned.</summary>
    private static RectangularClusterBoundary Boundary(bool sideways) => sideways
        // Turned for Right, the layout's left edge becomes the board's top.
        ? new RectangularClusterBoundary { LeftMargin = ClusterTitle, RightMargin = Margin, TopMargin = Margin, BottomMargin = Margin }
        : new RectangularClusterBoundary { TopMargin = ClusterTitle, LeftMargin = Margin, RightMargin = Margin, BottomMargin = Margin };
}
