namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A closed sprint: the scope on its first day and the completed part on its last.</summary>
public sealed record VelocitySprintDto(Guid IterationId, string Name, DateOnly StartDate, DateOnly EndDate, decimal Committed, decimal Completed);
