using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The icon item (W4 D1): <c>icon</c> names it as <c>set:name</c>, <c>lucide</c> (general icons, drawn in
/// <c>style.stroke</c>) or <c>simple</c> (technology logos, drawn in <c>style.fill</c>, their brand color when made, D4).
/// The names come from <c>IconSets/icons.json</c>, generated with the web's icon sets (client-web/scripts/build-board-icons.mjs).
/// </summary>
public static class BoardIcons
{
    public const string Type = "icon";
    public const string General = "lucide";
    public const string Logo = "simple";
    public const double DefaultSize = 64;

    private sealed record Names(IReadOnlyList<string> Lucide, IReadOnlyDictionary<string, string> Simple);

    private static readonly Lazy<Names> All = new(() =>
    {
        using var stream = typeof(BoardIcons).Assembly.GetManifestResourceStream("Pottmayer.Pandora.Modules.Whiteboards.Domain.IconSets.icons.json")!;
        return JsonSerializer.Deserialize<Names>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    });

    private static readonly Lazy<HashSet<string>> Known = new(() =>
        [.. All.Value.Lucide.Select(n => $"{General}:{n}"), .. All.Value.Simple.Keys.Select(n => $"{Logo}:{n}")]);

    public static bool IsLogo(string icon) => icon.StartsWith(Logo + ":", StringComparison.Ordinal);

    /// <summary>A logo's brand color (<c>#rrggbb</c>), or null for a general icon or an unknown name.</summary>
    public static string? BrandColor(string icon) =>
        IsLogo(icon) ? All.Value.Simple.GetValueOrDefault(icon[(Logo.Length + 1)..]) : null;

    /// <summary>The problem with a name an agent gives (D5), naming up to five close ones; null when it exists.</summary>
    public static string? CheckName(string? icon)
    {
        if (icon is null) return "an icon needs icon, as lucide:server or simple:postgresql";
        if (Known.Value.Contains(icon)) return null;
        var colon = icon.IndexOf(':');
        var set = colon < 0 ? null : icon[..colon];
        var name = colon < 0 ? icon : icon[(colon + 1)..];
        var candidates = set is General or Logo ? Known.Value.Where(k => k.StartsWith(set + ":", StringComparison.Ordinal)) : Known.Value;
        var close = candidates
            .Select(k => (Name: k, Distance: Distance(name, k[(k.IndexOf(':') + 1)..])))
            .OrderBy(c => c.Distance).ThenBy(c => c.Name, StringComparer.Ordinal).Take(5).Select(c => c.Name);
        return $"icon {icon} does not exist; close ones: {string.Join(", ", close)}";
    }

    /// <summary>
    /// A stored icon item's own field, on whole-document saves: the name's form and set. A name the
    /// set no longer has is kept (the web draws a placeholder), so a newer icon set never blocks saving an old board.
    /// </summary>
    public static string? Check(JsonObject item)
    {
        var icon = BoardDocument.AsString(item["icon"]);
        if (icon is null || !(icon.StartsWith(General + ":", StringComparison.Ordinal) || IsLogo(icon)) || icon.EndsWith(':'))
            return "icon must be lucide:<name> or simple:<name>";
        return null;
    }

    /// <summary>
    /// How many single-letter edits turn one name into the other; a name that contains the other counts as one edit,
    /// so "postgres" finds "postgresql".
    /// </summary>
    private static int Distance(string a, string b)
    {
        if (a.Length > 0 && (b.Contains(a, StringComparison.Ordinal) || a.Contains(b, StringComparison.Ordinal))) return 1;
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = above;
            }
        }

        return row[b.Length];
    }
}
