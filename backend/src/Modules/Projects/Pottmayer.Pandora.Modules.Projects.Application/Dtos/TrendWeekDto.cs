namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>One week of a trend: created, first completed, and still open at its end.</summary>
public sealed record TrendWeekDto(DateOnly WeekStart, int Opened, int Closed, int Open);
