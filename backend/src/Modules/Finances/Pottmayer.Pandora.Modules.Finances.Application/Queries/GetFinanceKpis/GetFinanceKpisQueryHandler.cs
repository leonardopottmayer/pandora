using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinanceKpis;

public sealed class GetFinanceKpisQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetFinanceKpisQuery, FinanceKpisDto>
{
    protected override async Task<Result<FinanceKpisDto>> HandleAsync(GetFinanceKpisQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var filter = LedgerAnalytics.CurrencyOnly(input.Currency);
        var (from, to) = LedgerAnalytics.Month(input.Month);
        var (previousFrom, previousTo) = LedgerAnalytics.Month(from.AddMonths(-1));
        if (LedgerAnalytics.Validate(filter, previousFrom, to) is { } error)
            return Fail(error);

        // The current month counts up to today and the month before up to the same day; a past month counts whole.
        var current = input.Today >= from && input.Today <= to;
        var cut = current ? input.Today : to;
        var previousCut = current ? previousFrom.AddDays(Math.Min(input.Today.Day, previousTo.Day) - 1) : previousTo;

        var rows = await LedgerAnalytics.LoadAsync(factory, input.UserId, filter, previousFrom, to, ct);
        var spent = rows.Where(r => r.OccurredOn >= from && r.OccurredOn <= cut).Sum(r => r.Spent);
        var spentPrevious = rows.Where(r => r.OccurredOn <= previousCut).Sum(r => r.Spent);
        var earned = rows.Where(r => r.OccurredOn >= from).Sum(r => r.Earned);

        var (netWorth, next) = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var code = CurrencyCode.Create(input.Currency);
            var accountIds = (await ctx.AcquireRepository<IAccountRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(a => a.Currency == code).Select(a => a.Id).ToHashSet();
            var balances = (await ctx.AcquireRepository<ILedgerAnalyticsReader>().AccountMonthSumsAsync(input.UserId, input.Currency, DateOnly.MaxValue, token))
                .Where(s => accountIds.Contains(s.AccountId))
                .Sum(s => s.Amount * TransactionKind.FromValue(s.Kind).Sign);
            var positions = (await ctx.AcquireRepository<IPositionRepository>().ListAsync(input.UserId, null, openOnly: true, token))
                .Where(p => accountIds.Contains(p.AccountId))
                .ToList();
            var invested = (await PositionReader.ReadAsync(ctx, input.UserId, positions, token)).Sum(p => p.CurrentValue);

            var cardIds = (await ctx.AcquireRepository<ICardRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(c => c.Currency == code).Select(c => c.Id).ToHashSet();
            var next = (await ctx.AcquireRepository<ICardStatementRepository>().GetUnpaidAsync(input.UserId, token))
                .Where(s => cardIds.Contains(s.CardId) && s.RemainingAmount > 0)
                .OrderBy(s => s.DueDate)
                .Select(s => new NextStatementDto(s.Id, s.CardId, s.RemainingAmount, s.DueDate))
                .FirstOrDefault();
            return (balances + invested, next);
        }, cancellationToken: ct);

        return Ok(new FinanceKpisDto(netWorth, spent, spentPrevious, earned, next));
    }
}
