using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTopExpenses;

public sealed class GetTopExpensesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetTopExpensesQuery, IReadOnlyList<TopExpenseDto>>
{
    private const int MaxLimit = 50;

    protected override async Task<Result<IReadOnlyList<TopExpenseDto>>> HandleAsync(GetTopExpensesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (LedgerAnalytics.Validate(input.Filter, input.From, input.To) is { } error)
            return Fail(error);
        if (input.Limit is < 1 or > MaxLimit)
            return Fail(AnalyticsErrors.InvalidLimit);

        var expenses = await factory.ExecuteAsync(FinancesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ILedgerAnalyticsReader>().TopExpensesAsync(
                input.UserId, input.Filter.Currency, input.From, input.To,
                new LedgerPlaces(input.Filter.AccountIds, input.Filter.CardIds), input.Limit, token),
            cancellationToken: ct);

        return Ok(expenses
            .Select(t => new TopExpenseDto(t.Id, t.OccurredOn, t.Description, t.Amount, t.SystemCategoryId ?? t.UserCategoryId, t.AccountId, t.CardId))
            .ToList());
    }
}
