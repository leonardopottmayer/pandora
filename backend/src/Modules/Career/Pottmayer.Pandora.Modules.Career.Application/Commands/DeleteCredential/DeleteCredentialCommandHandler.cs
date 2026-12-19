using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCredential;

public sealed class DeleteCredentialCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<DeleteCredentialCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteCredentialCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var credentials = ctx.AcquireRepository<ICredentialRepository>();
            var credential = await credentials.FindForUserAsync(input.CredentialId, input.UserId, token);
            if (credential is null) return Fail([CareerErrors.CredentialNotFound]);
            await credentials.RemoveAsync(credential, token);
            return Ok(true);
        }, cancellationToken: ct);
    }
}
