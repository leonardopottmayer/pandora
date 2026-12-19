using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetRuleProfiles;

public sealed class GetRuleProfilesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetRuleProfilesQuery, IReadOnlyList<RuleProfileDto>>
{
    protected override async Task<Result<IReadOnlyList<RuleProfileDto>>> HandleAsync(GetRuleProfilesQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var profiles = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IRuleProfileRepository>().ListForUserAsync(userId, token), cancellationToken: ct);
        return Ok([.. profiles.Select(RuleProfileDto.From)]);
    }
}
