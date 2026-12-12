namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

internal static class Names
{
    /// <summary>The trimmed name, or null when it is empty or longer than <paramref name="maxLength"/>.</summary>
    public static string? Clean(string? name, int maxLength)
    {
        var clean = name?.Trim();
        return string.IsNullOrEmpty(clean) || clean.Length > maxLength ? null : clean;
    }
}
