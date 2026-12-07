namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>The velocity of the last closed sprints, oldest first.</summary>
public sealed record VelocityDto(string Metric, IReadOnlyList<VelocitySprintDto> Sprints, decimal Average);
