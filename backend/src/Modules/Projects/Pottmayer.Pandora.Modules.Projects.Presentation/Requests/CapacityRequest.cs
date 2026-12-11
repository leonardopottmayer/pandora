namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="HoursPerDay">0 to 24.</param>
/// <param name="DaysOff">The member's own days off.</param>
public sealed record CapacityRequest(Guid UserId, decimal HoursPerDay, IReadOnlyList<DateOnly>? DaysOff);
