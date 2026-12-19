using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetLogEntries;

public sealed class GetLogEntriesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetLogEntriesQuery, IReadOnlyList<LogEntryDto>>
{
    protected override async Task<Result<IReadOnlyList<LogEntryDto>>> HandleAsync(GetLogEntriesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        return Ok(await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var entries = await ctx.AcquireRepository<ILogEntryRepository>().ListForUserAsync(
                input.UserId, new LogEntryFilter(input.From, input.To, input.ProjectId, input.Kind), token);
            var technologies = await TechnologyLinks.ByOwnerAsync(ctx.AcquireRepository<ITechnologyLinkRepository>(), [.. entries.Select(e => e.Id)], token);
            IReadOnlyList<LogEntryDto> dtos = [.. entries.Select(e => LogEntryDto.From(e, [.. technologies[e.Id]]))];
            return dtos;
        }, cancellationToken: ct));
    }
}
