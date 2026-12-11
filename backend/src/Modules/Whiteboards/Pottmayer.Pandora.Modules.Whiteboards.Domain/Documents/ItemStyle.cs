using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The style fields items share, each with its check. A type lists the ones it takes (<see cref="Check"/>); any other
/// field in its <c>style</c> is refused.
/// </summary>
public static class ItemStyle
{
    public static readonly IReadOnlyList<string> FontSizes = ["s", "m", "l", "xl"];
    public static readonly IReadOnlyList<string> Fonts = ["sans", "serif", "mono", "hand"];
    public static readonly IReadOnlyList<string> Alignments = ["left", "center", "right"];
    public static readonly IReadOnlyList<string> VerticalAlignments = ["top", "middle", "bottom"];
    public static readonly IReadOnlyList<string> Widths = ["s", "m", "l"];
    public static readonly IReadOnlyList<string> Dashes = ["solid", "dashed", "dotted"];
    public const double MinFillOpacity = 0.1;

    /// <summary>A sticky note's text can shrink to fit it.</summary>
    public const string AutoFontSize = "auto";

    public static StyleField Fill { get; } = new("fill", n => BoardColors.IsColor(Json.AsString(n)), "a palette color or #rrggbb");

    /// <summary>A fill that may also be <c>none</c> (frames, free text).</summary>
    public static StyleField FillOrNone { get; } = new("fill",
        n => Json.AsString(n) == BoardColors.None || BoardColors.IsColor(Json.AsString(n)), "a palette color, #rrggbb or none");

    public static StyleField FillOpacity { get; } = new("fillOpacity",
        n => Json.IsNumber(n, out var v) && v >= MinFillOpacity && v <= 1, $"a number from {MinFillOpacity} to 1");

    /// <summary>A flip card's back.</summary>
    public static StyleField BackFill { get; } = new("backFill", n => BoardColors.IsColor(Json.AsString(n)), "a palette color or #rrggbb");

    /// <summary>A code block's line numbers.</summary>
    public static StyleField LineNumbers { get; } = new("lineNumbers", Json.IsBool, "true or false");

    /// <summary>A code block's colors: <c>auto</c> follows the board's theme, <c>dark</c> is always dark.</summary>
    public static StyleField CodeTheme { get; } = OneOf("codeTheme", ["auto", "dark"]);

    public static StyleField Stroke { get; } = new("stroke", n => BoardColors.IsColor(Json.AsString(n)), "a palette color or #rrggbb");
    public static StyleField StrokeWidth { get; } = OneOf("strokeWidth", Widths);
    public static StyleField Dash { get; } = OneOf("dash", Dashes);
    public static StyleField FontSize { get; } = OneOf("fontSize", FontSizes);
    public static StyleField FontSizeOrAuto { get; } = OneOf("fontSize", [.. FontSizes, AutoFontSize]);
    public static StyleField Font { get; } = OneOf("font", Fonts);
    public static StyleField Align { get; } = OneOf("align", Alignments);
    public static StyleField VerticalAlign { get; } = OneOf("valign", VerticalAlignments);

    public static StyleField OneOf(string name, IReadOnlyList<string> values) =>
        new(name, n => values.Contains(Json.AsString(n)), Json.List(values));

    /// <summary>The first problem of an item's <c>style</c> (absent is fine), given the fields its type takes.</summary>
    public static string? Check(JsonNode? style, IReadOnlyList<StyleField> fields)
    {
        if (style is null) return null;
        if (style is not JsonObject values) return "style must be an object";
        foreach (var (key, value) in values)
        {
            var field = fields.FirstOrDefault(f => f.Name == key);
            if (field is null) return $"style has no field {key}; it takes {Json.List([.. fields.Select(f => f.Name)])}";
            if (!field.IsValid(value)) return $"style.{key} must be {field.Expected}";
        }

        return null;
    }
}

/// <summary>A style field: its name, its check and what it expects, for the message.</summary>
public sealed record StyleField(string Name, Func<JsonNode?, bool> IsValid, string Expected);
