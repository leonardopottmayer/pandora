namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>
/// Fractional ranks: strings over <c>0-9a-z</c> compared ordinally (the column is <c>COLLATE "C"</c>), read as the
/// base-36 digits of a fraction. A key made here never ends with '0', so there is always room below it.
/// </summary>
public static class Rank
{
    public const int MaxLength = 64;

    private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

    /// <summary>
    /// A key strictly between <paramref name="before"/> and <paramref name="after"/> (null: an open end).
    /// Throws when a key is not a rank or <paramref name="before"/> is not below <paramref name="after"/>.
    /// </summary>
    // ponytail: no rebalancing; ~300 inserts at the same spot reach MaxLength, renumber the project's ranks if that happens.
    public static string Between(string? before, string? after)
    {
        if (before is not null) Check(before);
        if (after is not null)
        {
            Check(after);
            if (after.All(c => c == '0')) throw new ArgumentException("Nothing is below an all-zero rank.", nameof(after));
        }
        if (before is not null && after is not null && string.CompareOrdinal(before, after) >= 0)
            throw new ArgumentException("The rank before must be lower than the rank after.", nameof(before));

        return Midpoint(before ?? string.Empty, after);
    }

    public static bool IsValid(string? rank) => !string.IsNullOrEmpty(rank) && rank.Length <= MaxLength && rank.All(Digits.Contains);

    private static void Check(string rank)
    {
        if (!IsValid(rank)) throw new ArgumentException($"'{rank}' is not a rank.", nameof(rank));
    }

    /// <summary>The key between a and b, a below b, with a read as padded by zeros on the right.</summary>
    private static string Midpoint(string a, string? b)
    {
        if (b is not null)
        {
            var n = 0;
            while (n < b.Length && (n < a.Length ? a[n] : '0') == b[n]) n++;
            // a is b without its trailing zeros: nothing fits between them.
            if (n == b.Length) throw new ArgumentException("There is no rank between these two.", nameof(b));
            if (n > 0) return b[..n] + Midpoint(n < a.Length ? a[n..] : string.Empty, b[n..]);
        }

        var da = a.Length > 0 ? Digits.IndexOf(a[0]) : 0;
        var db = b is not null ? Digits.IndexOf(b[0]) : Digits.Length;
        if (db - da > 1) return Digits[(da + db) / 2].ToString();

        // Consecutive digits: b's first digit alone fits when the rest of b is not all zeros; else go one digit deeper
        // after a's first digit, with no upper bound.
        if (b is { Length: > 1 } && b[1..].Any(c => c != '0')) return b[..1];
        return Digits[da] + Midpoint(a.Length > 1 ? a[1..] : string.Empty, null);
    }
}
