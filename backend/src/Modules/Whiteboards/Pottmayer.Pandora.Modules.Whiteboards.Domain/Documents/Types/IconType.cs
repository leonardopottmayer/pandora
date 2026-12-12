using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// An icon from a pack (<c>icon: "lucide.cloud"</c>, <c>"simple-icons.github"</c>) with a label under it. A general icon
/// is drawn in its <c>stroke</c>, a logo in its <c>fill</c>.
/// </summary>
public sealed partial class IconType : IBoardItemType
{
    private static readonly string[] Keys = ["icon", "text", "style"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.Stroke, ItemStyle.FontSize, ItemStyle.Font, ItemStyle.Align];

    public string Name => "icon";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board) =>
        !IconName().IsMatch(Json.AsString(item.Data["icon"]) ?? string.Empty)
            ? "data.icon must name an icon as pack.key, as lucide.cloud"
            : TextItems.Check(item.Data, Keys, Style);

    [GeneratedRegex("^[a-z0-9-]+\\.[a-z0-9-]+$")]
    private static partial Regex IconName();
}
