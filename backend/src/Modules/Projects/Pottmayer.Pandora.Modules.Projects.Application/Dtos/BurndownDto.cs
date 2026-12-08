namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A sprint's or a release's burndown (and burnup): one row per day.</summary>
/// <param name="Metric">points, hours or count.</param>
public sealed record BurndownDto(string Metric, DateOnly From, DateOnly To, IReadOnlyList<BurndownDayDto> Days);
