namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A member's capacity: hours per day, own days off, and the hours that makes in the sprint.</summary>
public sealed record CapacityRowDto(Guid UserId, decimal HoursPerDay, IReadOnlyList<DateOnly> DaysOff, decimal CapacityHours);
