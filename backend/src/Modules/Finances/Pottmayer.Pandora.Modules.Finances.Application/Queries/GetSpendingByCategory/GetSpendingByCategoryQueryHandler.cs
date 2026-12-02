using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByCategory;

public sealed class GetSpendingByCategoryQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetSpendingByCategoryQuery, IReadOnlyList<CategoryAmountDto>>
{
    protected override async Task<Result<IReadOnlyList<CategoryAmountDto>>> HandleAsync(GetSpendingByCategoryQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (LedgerAnalytics.Validate(input.Filter, input.From, input.To) is { } error)
            return Fail(error);

        var rows = await LedgerAnalytics.LoadAsync(factory, input.UserId, input.Filter, input.From, input.To, ct);

        // Opened on a parent, its own entries and each child's are listed; otherwise every root gets one slice.
        var opened = input.ParentId is not null;
        var scoped = opened ? rows.Where(r => r.RootCategoryId == input.ParentId) : rows;
        var slices = scoped
            .GroupBy(r => opened ? r.CategoryId : r.RootCategoryId)
            .Select(g => new CategoryAmountDto(g.Key, g.Sum(r => r.Spent), !opened && g.Any(r => r.CategoryId != r.RootCategoryId)))
            // A category whose refunds outweigh its purchases has nothing to draw in a share of spending.
            .Where(s => s.Amount > 0)
            .OrderByDescending(s => s.Amount)
            .ToList();

        return Ok(slices);
    }
}
