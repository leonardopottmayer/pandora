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
        return Ok(LedgerAnalytics.SpentByCategory(scoped, opened));
    }
}
