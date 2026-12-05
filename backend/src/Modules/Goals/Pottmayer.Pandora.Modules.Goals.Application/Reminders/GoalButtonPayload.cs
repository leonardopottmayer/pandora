using System.Globalization;

namespace Pottmayer.Pandora.Modules.Goals.Application.Reminders;

/// <summary>What a reminder button carries back (GO-19): <c>goal|{id}|{value}</c>, opaque to Channels.</summary>
public static class GoalButtonPayload
{
    public const string OwnerModule = "goals";
    public const string LogAction = "log";
    private const string Prefix = "goal|";

    public static string For(Guid goalId, decimal value) => $"{Prefix}{goalId}|{value.ToString(CultureInfo.InvariantCulture)}";

    public static bool TryParse(string? payload, out Guid goalId, out decimal value)
    {
        goalId = Guid.Empty;
        value = 0;
        if (payload is null || !payload.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        var parts = payload[Prefix.Length..].Split('|');
        return parts.Length == 2 && Guid.TryParse(parts[0], out goalId)
            && decimal.TryParse(parts[1], NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
