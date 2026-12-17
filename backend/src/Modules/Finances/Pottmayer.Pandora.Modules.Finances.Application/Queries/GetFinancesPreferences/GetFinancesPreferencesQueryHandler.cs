using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinancesPreferences;

/// <summary>The defaults when never saved.</summary>
public sealed class GetFinancesPreferencesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetFinancesPreferencesQuery, FinancesPreferencesDto>
{
    protected override async Task<Result<FinancesPreferencesDto>> HandleAsync(
        GetFinancesPreferencesQuery request, CancellationToken cancellationToken)
    {
        var preferences = await factory.ExecuteAsync(FinancesModule.DatabaseKey, (ctx, ct) =>
            ctx.AcquireRepository<IFinancesPreferencesRepository>().GetByIdAsync(request.Input.UserId, ct),
            cancellationToken: cancellationToken);

        return Ok(new FinancesPreferencesDto(preferences?.ReadReceiptsWithAi ?? false));
    }
}
