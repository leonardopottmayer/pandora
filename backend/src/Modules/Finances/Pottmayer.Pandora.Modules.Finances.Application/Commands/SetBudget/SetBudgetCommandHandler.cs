using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SetBudget;

public sealed class SetBudgetCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SetBudgetCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(SetBudgetCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Month(input.Month);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);
        if (input.Amount is <= 0)
            return Fail(BudgetErrors.InvalidAmount);

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            // OR-1: the category is a system one or the user's own, and it is an expense.
            var system = await ctx.AcquireRepository<ISystemCategoryReader>().GetAllAsync(null, includeInactive: true, token);
            var nature = system.FirstOrDefault(c => c.Id == input.CategoryId)?.Nature
                ?? (await ctx.AcquireRepository<IUserCategoryRepository>().FindByIdForUserAsync(input.CategoryId, input.UserId, token))?.Nature;
            if (nature is null) return Result<bool>.Failure([CategoryErrors.NotFound]);
            if (nature != TransactionNature.Expense) return Result<bool>.Failure([BudgetErrors.NotExpenseCategory]);

            var repo = ctx.AcquireRepository<IBudgetRepository>();
            var existing = await repo.FindAsync(input.UserId, input.CategoryId, input.Currency, from, token);
            if (existing is null)
                await repo.AddAsync(Budget.Create(input.UserId, input.CategoryId, input.Currency, from, input.Amount, timeProvider), token);
            else
            {
                existing.Change(input.Amount, timeProvider);
                await repo.UpdateAsync(existing, token);
            }
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
