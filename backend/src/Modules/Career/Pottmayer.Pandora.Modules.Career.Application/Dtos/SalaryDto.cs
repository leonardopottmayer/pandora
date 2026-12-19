using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <summary>One value of a position's salary history. Private: never sent to AI.</summary>
public sealed record SalaryDto(
    Guid Id, Guid PositionId, DateOnly EffectiveFrom, decimal Amount, string Currency, string Period, string? Benefits, string? Note)
{
    public static SalaryDto From(Salary s) => new(s.Id, s.PositionId, s.EffectiveFrom, s.Amount, s.Currency, s.Period, s.Benefits, s.Note);
}
