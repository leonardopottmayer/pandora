using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>The colors a board names; the web maps each to the theme. A <c>#rrggbb</c> hex is allowed too.</summary>
public static partial class BoardColors
{
    public static readonly IReadOnlyList<string> Palette =
        ["white", "gray", "black", "yellow", "orange", "red", "pink", "purple", "blue", "cyan", "green", "lime"];

    /// <summary>A fill that draws nothing, for the items that allow it.</summary>
    public const string None = "none";

    public static bool IsColor(string? color) => color is not null && (Palette.Contains(color) || HexColor().IsMatch(color));

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();
}
