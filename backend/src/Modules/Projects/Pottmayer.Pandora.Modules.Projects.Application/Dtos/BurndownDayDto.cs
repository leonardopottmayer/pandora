namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>One day of a burndown. Days after today carry only the ideal line.</summary>
/// <param name="Ideal">Null when there is no ideal line (a release without a target date).</param>
public sealed record BurndownDayDto(DateOnly Day, decimal? Remaining, decimal? Completed, decimal? Scope, decimal? Ideal);
