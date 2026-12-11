using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>A shape from a library (<c>shape: "basic.rectangle"</c>) with text inside.</summary>
public sealed partial class ShapeType : IBoardItemType
{
    private static readonly string[] Keys = ["shape", "text", "style"];
    private static readonly StyleField[] Style =
    [
        ItemStyle.Fill, ItemStyle.FillOpacity, ItemStyle.Stroke, ItemStyle.StrokeWidth, ItemStyle.Dash,
        ItemStyle.FontSize, ItemStyle.Font, ItemStyle.Align, ItemStyle.VerticalAlign,
    ];

    public string Name => "shape";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board) =>
        !ShapeName().IsMatch(Json.AsString(item.Data["shape"]) ?? string.Empty)
            ? "data.shape must name a shape as library.name, as basic.rectangle"
            : TextItems.Check(item.Data, Keys, Style);

    [GeneratedRegex("^[a-z0-9-]+\\.[a-z0-9-]+$")]
    private static partial Regex ShapeName();
}
