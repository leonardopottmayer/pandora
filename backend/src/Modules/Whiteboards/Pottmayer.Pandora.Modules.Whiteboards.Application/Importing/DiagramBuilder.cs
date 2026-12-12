using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

/// <summary>
/// Collects what an import makes: board items in the document's format (with rich text, z in the order added) and the
/// warnings for what was skipped.
/// </summary>
public sealed partial class DiagramBuilder
{
    public const int MaxNodes = 500;

    private int _z;
    public List<JsonObject> Items { get; } = [];
    public List<string> Warnings { get; } = [];

    public void Warn(string warning)
    {
        // ponytail: the first 50 warnings say enough; the count of the rest would be noise.
        if (Warnings.Count < 50) Warnings.Add(warning);
    }

    /// <summary>An item with a box; <paramref name="data"/> is the type's own fields.</summary>
    public JsonObject Box(string id, string type, Box box, JsonObject data, string? parent = null)
    {
        var item = new JsonObject
        {
            ["id"] = id, ["type"] = type, ["x"] = box.X, ["y"] = box.Y, ["w"] = box.W, ["h"] = box.H,
            ["rotation"] = 0, ["z"] = ++_z, ["data"] = data,
        };
        if (parent is not null) item["parent"] = parent;
        Items.Add(item);
        return item;
    }

    /// <summary>A connector from one item to another, both ends anchored automatically.</summary>
    public JsonObject Connector(string id, string from, string to, JsonObject style, string? label = null, string routing = "elbow")
    {
        var data = new JsonObject
        {
            ["from"] = new JsonObject { ["item"] = from, ["anchor"] = "auto" },
            ["to"] = new JsonObject { ["item"] = to, ["anchor"] = "auto" },
            ["routing"] = routing,
            ["style"] = style,
        };
        if (!string.IsNullOrWhiteSpace(label)) data["label"] = Rich(label);
        var item = new JsonObject { ["id"] = id, ["type"] = "connector", ["z"] = ++_z, ["data"] = data };
        Items.Add(item);
        return item;
    }

    /// <summary>A connector's style: gray, medium, with the given dash and arrows.</summary>
    public static JsonObject Line(string dash = "solid", string start = "none", string end = "triangle", string width = "m") => new()
    {
        ["stroke"] = "gray", ["strokeWidth"] = width, ["dash"] = dash, ["startArrow"] = start, ["endArrow"] = end,
    };

    /// <summary>Rich text: a paragraph per line, with one color over all of it when given.</summary>
    public static JsonArray Rich(string text, string? color = null)
    {
        var blocks = new JsonArray();
        foreach (var line in text.Replace("\r", "").Split('\n'))
        {
            var content = new JsonArray();
            if (line.Length > 0)
            {
                var run = new JsonObject { ["text"] = line };
                if (color is not null)
                    run["marks"] = new JsonArray(new JsonObject { ["type"] = "color", ["attrs"] = new JsonObject { ["color"] = color } });
                content.Add(run);
            }

            blocks.Add(new JsonObject { ["type"] = "paragraph", ["content"] = content });
        }

        return blocks;
    }

    /// <summary>A size that fits <paramref name="text"/> in a shape of at least <paramref name="w"/>×<paramref name="h"/>.</summary>
    public static (double W, double H) Fit(string text, double w, double h, double widen = 1)
    {
        var lines = text.Split('\n');
        // ponytail: about 8.5 board units a character at the usual font size; measuring for real needs the web's fonts.
        var longest = lines.Max(l => l.Length);
        return (Math.Clamp(Math.Ceiling((longest * 8.5 + 40) * widen / 10) * 10, w, 480), Math.Max(h, lines.Length * 22 + 36));
    }

    /// <summary>A board color from a CSS one: <c>#rgb</c>, <c>#rrggbb</c> (alpha dropped), or a palette name; null when not one.</summary>
    public static string? Color(string? css)
    {
        if (string.IsNullOrWhiteSpace(css)) return null;
        var value = css.Trim().ToLowerInvariant();
        if (BoardColors.Palette.Contains(value)) return value;
        var hex = HexColor().Match(value);
        if (!hex.Success) return null;
        var digits = hex.Groups[1].Value;
        return digits.Length switch
        {
            3 or 4 => "#" + string.Concat(digits[..3].Select(c => $"{c}{c}")),
            _ => "#" + digits[..6],
        };
    }

    /// <summary>A CSS length's number (<c>2px</c> → 2), or null.</summary>
    public static double? Number(string? css) =>
        css is not null && double.TryParse(NumberPart().Match(css).Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

    /// <summary>A stroke width name from a pixel width.</summary>
    public static string Width(double? px) => px switch { null => "m", <= 1.5 => "s", <= 3 => "m", _ => "l" };

    [GeneratedRegex("^#([0-9a-f]{3}|[0-9a-f]{4}|[0-9a-f]{6}|[0-9a-f]{8})$")]
    private static partial Regex HexColor();

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex NumberPart();
}
