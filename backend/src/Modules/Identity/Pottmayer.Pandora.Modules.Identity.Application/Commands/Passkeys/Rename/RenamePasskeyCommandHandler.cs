using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.Rename;

public sealed class RenamePasskeyCommandHandler(IUnitOfWorkFactory factory)
    : CommandHandlerBase<RenamePasskeyCommand, PasskeyDto>
{
    protected override async Task<Result<PasskeyDto>> HandleAsync(RenamePasskeyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!Passkey.IsValidName(input.Name))
            return Fail(IdentityErrors.InvalidPasskeyName);

        var renamed = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var passkeys = ctx.AcquireRepository<IPasskeyRepository>();
            var passkey = await passkeys.GetByIdAsync(input.PasskeyId, token);
            if (passkey is null || passkey.UserId != input.UserId) return null;

            passkey.Rename(input.Name);
            await passkeys.UpdateAsync(passkey, token);
            return passkey;
        }, cancellationToken: ct);

        return renamed is null ? Fail(IdentityErrors.PasskeyNotFound) : Ok(PasskeyDto.From(renamed));
    }
}
