using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>What an image item takes from its uploaded image: its file name and size.</summary>
public sealed record BoardImageInfo(string Name, int Width, int Height);

/// <summary>
/// Images and pen strokes (spec Q5). An <c>image</c> item shows an uploaded image by its id (<c>image</c>) and keeps
/// its file name (<c>name</c>). A <c>pen</c> item holds a stroke: <c>points</c> is a flat list
/// <c>x0, y0, x1, y1, …</c> relative to its box, each from 0 to 1, so resizing the box scales the stroke.
/// </summary>
public static class BoardMedia
{
    public const string Image = "image";
    public const string Pen = "pen";

    /// <summary>How many numbers a stroke holds at most (5,000 points).</summary>
    public const int MaxPointNumbers = 10_000;

    /// <summary>A new image fits within this many units on its longer side, keeping its proportions.</summary>
    public const double FitSide = 800;

    public static readonly IReadOnlyList<string> Widths = ["s", "m", "l"];

    public static bool IsImage(JsonObject item) => BoardDocument.AsString(item["type"]) == Image;

    public static bool IsPen(JsonObject item) => BoardDocument.AsString(item["type"]) == Pen;

    /// <summary>The problem of an image item's own fields, or null.</summary>
    public static string? CheckImage(JsonObject item) =>
        string.IsNullOrEmpty(BoardDocument.AsString(item["image"])) ? "needs image, the id of an uploaded image" : null;

    /// <summary>The problem of a pen item's own fields, or null.</summary>
    public static string? CheckPen(JsonObject item)
    {
        if (item["points"] is not JsonArray points) return "needs points";
        var problem = CheckPoints(points.Select(p => BoardDocument.IsNumber(p, out var n) ? n : double.NaN).ToList());
        if (problem is not null) return problem;
        if (item["style"]?["strokeWidth"] is { } width && !Widths.Contains(BoardDocument.AsString(width)))
            return "strokeWidth must be s, m or l";
        return null;
    }

    public static string? CheckPoints(IReadOnlyList<double> points)
    {
        if (points.Count < 4 || points.Count > MaxPointNumbers || points.Count % 2 != 0)
            return $"points must be an even count of 4 to {MaxPointNumbers} numbers";
        return points.Any(p => !(p >= 0 && p <= 1)) ? "points must be numbers from 0 to 1" : null;
    }

    /// <summary>A width and height fitting the image within <see cref="FitSide"/>, keeping its proportions.</summary>
    public static (double W, double H) Fit(BoardImageInfo image)
    {
        var scale = Math.Min(1, FitSide / Math.Max(image.Width, image.Height));
        return (Math.Max(1, Math.Round(image.Width * scale)), Math.Max(1, Math.Round(image.Height * scale)));
    }
}
