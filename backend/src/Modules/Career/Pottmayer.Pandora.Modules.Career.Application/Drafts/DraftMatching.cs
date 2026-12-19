using System.Globalization;
using System.Text;

namespace Pottmayer.Pandora.Modules.Career.Application.Drafts;

/// <summary>
/// How a draft is compared with what the user already has (spec §7.1): suggestions only, never applied by themselves.
/// </summary>
public static class DraftMatching
{
    private static readonly HashSet<string> CompanySuffixes =
        ["ltda", "sa", "s a", "inc", "ltd", "llc", "me", "eireli", "corp", "co", "gmbh"];

    // ponytail: a short alias list in code; grows when an import misses an obvious one.
    private static readonly Dictionary<string, string> TechnologyAliases = new()
    {
        ["dotnet"] = ".net",
        [".net core"] = ".net",
        ["asp.net core"] = "asp.net",
        ["postgres"] = "postgresql",
        ["js"] = "javascript",
        ["ts"] = "typescript",
        ["node"] = "node.js",
        ["nodejs"] = "node.js",
        ["reactjs"] = "react",
        ["react.js"] = "react",
        ["golang"] = "go",
        ["k8s"] = "kubernetes",
        ["csharp"] = "c#",
        ["c sharp"] = "c#",
        ["mssql"] = "sql server",
        ["amazon web services"] = "aws",
    };

    /// <summary>Lower case, no accents, single spaces.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var builder = new StringBuilder();
        foreach (var c in text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
        }
        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>A company name without punctuation and legal suffixes ("Acme Ltda." and "ACME" are the same).</summary>
    public static string CompanyKey(string? name)
    {
        var words = new string(Normalize(name).Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        while (words.Count > 1 && CompanySuffixes.Contains(words[^1])) words.RemoveAt(words.Count - 1);
        if (words.Count > 2 && CompanySuffixes.Contains($"{words[^2]} {words[^1]}")) words.RemoveRange(words.Count - 2, 2);
        return string.Join(' ', words);
    }

    /// <summary>A technology name with its known alias resolved (".NET" and "dotnet" are the same).</summary>
    public static string TechnologyKey(string? name)
    {
        var key = Normalize(name);
        return TechnologyAliases.GetValueOrDefault(key, key);
    }

    /// <summary>Whether two periods share a day; an open end is still running.</summary>
    public static bool Overlaps(DateOnly start, DateOnly? end, DateOnly otherStart, DateOnly? otherEnd) =>
        start <= (otherEnd ?? DateOnly.MaxValue) && otherStart <= (end ?? DateOnly.MaxValue);
}
