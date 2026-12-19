using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetProfile;

public sealed class GetProfileQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : QueryHandlerBase<GetProfileQuery, ProfileDto>
{
    protected override async Task<Result<ProfileDto>> HandleAsync(GetProfileQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var profile = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IProfileRepository>().FindForUserAsync(userId, token), cancellationToken: ct);
        return Ok(ProfileDto.From(profile ?? Profile.Empty(userId, timeProvider)));
    }
}
