namespace Pottmayer.Pandora.Modules.Radar.Domain.Values;

/// <summary>Whether a source or topic is fetched: active, paused by the user or after 5 failures in a row, or failing (still retried).</summary>
public static class FetchStatus
{
    public const string Active = "active";
    public const string Paused = "paused";
    public const string Failing = "failing";

    public static readonly IReadOnlyList<string> All = [Active, Paused, Failing];

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}
