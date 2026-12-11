namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="DaysOff">The team's days off.</param>
public sealed record UpdateIterationRequest(
    string Name, DateOnly? StartDate, DateOnly? EndDate, string? Goal, IReadOnlyList<DateOnly>? DaysOff);
