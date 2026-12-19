using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

/// <summary>
/// One value in a position's salary history (car004). Private: kept apart from the other facts so nothing
/// that builds AI context ever reads it (spec D3).
/// </summary>
public sealed partial class Salary : AggregateRoot<Guid>
{
    public Guid UserId { get; private set; }
    public Guid PositionId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string Period { get; private set; } = string.Empty;
    public string? Benefits { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Salary() { }

    /// <summary>The caller checks that the position is the user's.</summary>
    public static Result<Salary> Create(Guid userId, Guid positionId, SalaryFields fields, TimeProvider time)
    {
        var salary = new Salary { Id = Guid.CreateVersion7(), UserId = userId, PositionId = positionId, CreatedAt = time.GetUtcNow() };
        var applied = salary.Apply(fields);
        return applied.IsSuccess ? Result<Salary>.Success(salary) : Result<Salary>.Failure(applied.Errors);
    }

    public Result Update(SalaryFields fields, TimeProvider time)
    {
        var applied = Apply(fields);
        if (applied.IsSuccess) UpdatedAt = time.GetUtcNow();
        return applied;
    }

    private Result Apply(SalaryFields fields)
    {
        var currency = fields.Currency?.Trim().ToUpperInvariant() ?? "";
        var benefits = Text.Optional(fields.Benefits);
        var note = Text.Optional(fields.Note);
        if (fields.Amount is < 0 or >= 1_000_000_000_000m || !CurrencyCode().IsMatch(currency)
            || !SalaryPeriods.All.Contains(fields.Period) || benefits?.Length > 1_000 || note?.Length > 1_000)
            return Result.Failure([CareerErrors.InvalidSalary]);

        (EffectiveFrom, Amount, Currency, Period, Benefits, Note) =
            (fields.EffectiveFrom, decimal.Round(fields.Amount, 2), currency, fields.Period, benefits, note);
        return Result.Success();
    }

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyCode();
}

public sealed record SalaryFields(DateOnly EffectiveFrom, decimal Amount, string Currency, string Period, string? Benefits, string? Note);
