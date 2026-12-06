using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>An item's key: the project key and the item number (<c>PAN-123</c>).</summary>
public sealed partial record ItemKey(string ProjectKey, int Number)
{
    public static ItemKey? TryParse(string? value)
    {
        var match = value is null ? null : Pattern().Match(value.Trim().ToUpperInvariant());
        return match is { Success: true } && int.TryParse(match.Groups[2].Value, out var number) && number > 0
            ? new ItemKey(match.Groups[1].Value, number)
            : null;
    }

    public override string ToString() => $"{ProjectKey}-{Number}";

    [GeneratedRegex(@"^([A-Z][A-Z0-9]{1,9})-(\d{1,9})$")]
    private static partial Regex Pattern();
}
