using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Security.Passkeys.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.BeginSignIn;

public sealed class BeginPasskeySignInCommandHandler(IPasskeyService passkeys)
    : CommandHandlerBase<BeginPasskeySignInCommand, PasskeyCeremonyDto>
{
    protected override async Task<Result<PasskeyCeremonyDto>> HandleAsync(BeginPasskeySignInCommand request, CancellationToken ct)
        => Ok(PasskeyCeremonyDto.From(await passkeys.BeginSignInAsync(ct)));
}
