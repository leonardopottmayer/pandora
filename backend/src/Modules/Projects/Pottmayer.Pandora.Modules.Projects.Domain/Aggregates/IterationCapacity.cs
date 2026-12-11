namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A member's capacity in a sprint (prj021): hours per working day and their own days off.</summary>
public sealed class IterationCapacity
{
    public Guid IterationId { get; private set; }
    public Guid UserId { get; private set; }
    public decimal HoursPerDay { get; private set; }
    public DateOnly[] DaysOff { get; private set; } = [];

    private IterationCapacity() { }

    internal static IterationCapacity Create(Guid iterationId, Guid userId, decimal hoursPerDay, DateOnly[] daysOff) =>
        new() { IterationId = iterationId, UserId = userId, HoursPerDay = hoursPerDay, DaysOff = daysOff };

    internal void Set(decimal hoursPerDay, DateOnly[] daysOff) => (HoursPerDay, DaysOff) = (hoursPerDay, daysOff);
}
