using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetCredentials;

public sealed class GetCredentialsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetCredentialsQuery, IReadOnlyList<CredentialDto>>
{
    protected override async Task<Result<IReadOnlyList<CredentialDto>>> HandleAsync(GetCredentialsQuery request, CancellationToken ct)
    {
        var userId = request.Input.UserId;
        var credentials = await factory.ExecuteAsync(CareerModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ICredentialRepository>().ListForUserAsync(userId, token), cancellationToken: ct);
        return Ok([.. credentials.Select(CredentialDto.From)]);
    }
}
