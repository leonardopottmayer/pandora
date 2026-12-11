namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A release on the roadmap, drawn as a marker on its target date.</summary>
public sealed record RoadmapReleaseDto(Guid Id, string Name, DateOnly? TargetDate, string State);
