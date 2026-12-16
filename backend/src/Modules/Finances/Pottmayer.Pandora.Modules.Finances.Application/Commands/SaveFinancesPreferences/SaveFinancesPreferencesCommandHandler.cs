using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveFinancesPreferences;

public sealed class SaveFinancesPreferencesCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<SaveFinancesPreferencesCommand, FinancesPreferencesDto>
{
    protected override async Task<Result<FinancesPreferencesDto>> HandleAsync(SaveFinancesPreferencesCommand request, CancellationToken ct)
    {
        var input = request.Input;

        await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<IFinancesPreferencesRepository>();
            var preferences = await repo.GetByIdAsync(input.UserId, token);
            if (preferences is null)
            {
                await repo.AddAsync(FinancesPreferences.Create(input.UserId, input.ReadReceiptsWithAi), token);
                return;
            }

            preferences.Update(input.ReadReceiptsWithAi);
            await repo.UpdateAsync(preferences, token);
        }, cancellationToken: ct);

        return Ok(new FinancesPreferencesDto(input.ReadReceiptsWithAi));
    }
}
