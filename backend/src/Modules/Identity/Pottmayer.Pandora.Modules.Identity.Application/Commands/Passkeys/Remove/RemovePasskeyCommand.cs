using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.Remove;

public sealed record RemovePasskeyInput(Guid UserId, Guid PasskeyId, string Password);

public sealed class RemovePasskeyCommand(RemovePasskeyInput input)
    : CommandBase<RemovePasskeyInput, bool>(input);
