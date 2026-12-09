using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// One shape of a library (spec Q7 D3): its name (<c>library.name</c>), its default size, the text sections it has
/// besides its main text, its default colors, and the shape a new child of it takes in a tree (W3).
/// </summary>
public sealed record ShapeInfo(string Name, double W, double H, IReadOnlyList<string>? Sections = null, string? Fill = null,
    string? Stroke = null, string? Child = null)
{
    public string Library => Name[..Name.IndexOf('.')];

    public IReadOnlyList<string> SectionKeys => Sections ?? [];
}

/// <summary>
/// The shapes the web draws (spec Q7 D3), from <c>Shapes/shapes.json</c>; an engine test reads the same file. A shape
/// outside it is still kept on a board (spec §4, "unknown is kept"); it only gets no defaults.
/// </summary>
public static class ShapeCatalog
{
    private static readonly Lazy<IReadOnlyList<ShapeInfo>> All = new(() =>
    {
        var assembly = typeof(ShapeCatalog).Assembly;
        using var stream = assembly.GetManifestResourceStream("Pottmayer.Pandora.Modules.Whiteboards.Domain.Shapes.shapes.json")!;
        return JsonSerializer.Deserialize<List<ShapeInfo>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    });

    private static readonly Lazy<IReadOnlyDictionary<string, ShapeInfo>> ByName =
        new(() => All.Value.ToDictionary(s => s.Name, StringComparer.Ordinal));

    /// <summary>Every shape, by library, in the order the web shows them.</summary>
    public static IReadOnlyList<ShapeInfo> Shapes => All.Value;

    public static ShapeInfo? Find(string? name) => name is null ? null : ByName.Value.GetValueOrDefault(name);
}
