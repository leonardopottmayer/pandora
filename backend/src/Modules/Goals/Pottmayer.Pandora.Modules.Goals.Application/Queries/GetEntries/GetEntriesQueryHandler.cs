using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetEntries;

public sealed class GetEntriesQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetEntriesQuery, IReadOnlyList<GoalEntryDto>>
{
    // A yearly goal's history (five years on the chart) is the longest anything asks for.
    private const int MaxDays = 366 * 6;

    protected override async Task<Result<IReadOnlyList<GoalEntryDto>>> HandleAsync(GetEntriesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.To < input.From || input.To.DayNumber - input.From.DayNumber > MaxDays) return Fail(GoalErrors.InvalidRange);

        var entries = await factory.ExecuteAsync(GoalsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IGoalEntryRepository>().ListAsync(input.UserId, input.From, input.To, input.GoalId, token),
            cancellationToken: ct);
        return Ok([.. entries.Select(GoalEntryDto.From)]);
    }
}
