namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>One day of a cumulative flow.</summary>
public sealed record FlowDayDto(DateOnly Day, int Proposed, int InProgress, int Resolved, int Completed);
