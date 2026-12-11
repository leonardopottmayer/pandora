using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A shape from a library (<c>shape: "basic.rectangle"</c>) with text inside; a shape with compartments (a UML class)
/// keeps each one's text in <c>sections</c>, by the section's key (<c>{ "attributes": [...], "methods": [...] }</c>).
/// </summary>
public sealed partial class ShapeType : IBoardItemType
{
    private static readonly string[] Keys = ["shape", "text", "sections", "style"];
    private static readonly StyleField[] Style =
    [
        ItemStyle.Fill, ItemStyle.FillOpacity, ItemStyle.Stroke, ItemStyle.StrokeWidth, ItemStyle.Dash,
        ItemStyle.FontSize, ItemStyle.Font, ItemStyle.Align, ItemStyle.VerticalAlign,
    ];

    public string Name => "shape";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (!ShapeName().IsMatch(Json.AsString(item.Data["shape"]) ?? string.Empty))
            return "data.shape must name a shape as library.name, as basic.rectangle";
        if (item.Data["sections"] is { } sections)
        {
            if (sections is not JsonObject byKey) return "data.sections must be an object of texts by section";
            foreach (var (key, text) in byKey)
            {
                if (!SectionKey().IsMatch(key)) return $"data.sections has a bad key {key}: use letters, digits and -";
                if (RichText.Check(text) is { } problem) return $"sections.{key}: {problem}";
            }
        }
        return TextItems.Check(item.Data, Keys, Style);
    }

    [GeneratedRegex("^[a-z0-9-]+\\.[a-z0-9-]+$")]
    private static partial Regex ShapeName();

    [GeneratedRegex("^[a-z0-9-]{1,30}$")]
    private static partial Regex SectionKey();
}
