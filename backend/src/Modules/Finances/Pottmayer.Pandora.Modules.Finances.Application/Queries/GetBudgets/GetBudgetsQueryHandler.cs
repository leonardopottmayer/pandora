using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetBudgets;

public sealed class GetBudgetsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetBudgetsQuery, BudgetsDto>
{
    protected override async Task<Result<BudgetsDto>> HandleAsync(GetBudgetsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var filter = LedgerAnalytics.CurrencyOnly(input.Currency);
        var (from, to) = LedgerAnalytics.Month(input.Month);
        if (LedgerAnalytics.Validate(filter, from, to) is { } error)
            return Fail(error);

        var (periods, parents) = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var periods = await ctx.AcquireRepository<IBudgetRepository>().GetStartedAsync(input.UserId, input.Currency, from, token);
            var system = await ctx.AcquireRepository<ISystemCategoryReader>().GetAllAsync(null, includeInactive: true, token);
            var user = await ctx.AcquireRepository<IUserCategoryRepository>().GetAllForUserAsync(input.UserId, includeInactive: true, token);
            var parents = system.Select(c => (c.Id, c.ParentCategoryId)).Concat(user.Select(c => (c.Id, c.ParentCategoryId)))
                .ToDictionary(c => c.Id, c => c.ParentCategoryId);
            return (periods, parents);
        }, cancellationToken: ct);

        // The period in force is the latest one started by the month; an empty one ended the budget (OR-6).
        var budgets = periods.GroupBy(p => p.CategoryId)
            .Select(g => g.MaxBy(p => p.StartsOn)!)
            .Where(p => p.Amount is not null)
            .ToList();
        if (budgets.Count == 0) return Ok(new BudgetsDto(0, 0, 0, []));

        // OR-2/OR-3: the card 1 spending, with a child's entries counted in its parent too.
        var rows = await LedgerAnalytics.LoadAsync(factory, input.UserId, filter, from, to, ct);
        var days = to.Day;
        // OR-5: how far into the month today is; 0 for a month not started, all of it for a past one.
        var elapsed = input.Today < from ? 0 : input.Today > to ? days : input.Today.Day;

        BudgetStatusDto Status(Domain.Aggregates.Budget b)
        {
            var spent = rows.Where(r => r.CategoryId == b.CategoryId || r.RootCategoryId == b.CategoryId).Sum(r => r.Spent);
            var amount = b.Amount!.Value;
            return new BudgetStatusDto(b.CategoryId, parents.GetValueOrDefault(b.CategoryId), b.StartsOn, amount, spent,
                Math.Round(amount * elapsed / days, 2));
        }

        var items = budgets.Select(Status)
            .OrderByDescending(s => s.Spent / s.Amount)
            .ToList();

        // OR-4: a child whose parent has its own budget is already inside the parent's numbers.
        var budgeted = items.Select(i => i.CategoryId).ToHashSet();
        var top = items.Where(i => i.ParentCategoryId is not { } p || !budgeted.Contains(p)).ToList();
        return Ok(new BudgetsDto(
            top.Sum(i => i.Amount), top.Sum(i => i.Spent), top.Sum(i => i.Expected), items));
    }
}
