namespace Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

/// <summary>The four answers every review method understands. Stored as again, hard, good, easy.</summary>
public enum Rating { Again = 1, Hard = 2, Good = 3, Easy = 4 }

public static class RatingKeys
{
    public static string ToKey(this Rating rating) => rating.ToString().ToLowerInvariant();

    public static bool TryParse(string? value, out Rating rating)
    {
        rating = default;
        return value is "again" or "hard" or "good" or "easy" && Enum.TryParse(value, ignoreCase: true, out rating);
    }

    public static Rating Parse(string value) =>
        TryParse(value, out var rating) ? rating : throw new ArgumentException($"Unsupported rating: '{value}'.", nameof(value));
}
