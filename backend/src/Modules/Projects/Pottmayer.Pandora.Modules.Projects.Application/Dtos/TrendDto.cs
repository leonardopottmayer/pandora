namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>Items opened and closed per week (weeks start on Monday).</summary>
public sealed record TrendDto(IReadOnlyList<TrendWeekDto> Weeks);
