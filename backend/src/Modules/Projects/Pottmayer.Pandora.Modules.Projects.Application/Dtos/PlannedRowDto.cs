namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>The remaining work of the sprint's unfinished items assigned to a user (null: unassigned).</summary>
public sealed record PlannedRowDto(Guid? UserId, decimal RemainingWork);
