using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.Rename;

public sealed record RenamePasskeyInput(Guid UserId, Guid PasskeyId, string Name);

public sealed class RenamePasskeyCommand(RenamePasskeyInput input)
    : CommandBase<RenamePasskeyInput, PasskeyDto>(input);
