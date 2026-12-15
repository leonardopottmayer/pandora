using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.BeginRegistration;

public sealed record BeginPasskeyRegistrationInput(Guid UserId, string Password);

public sealed class BeginPasskeyRegistrationCommand(BeginPasskeyRegistrationInput input)
    : CommandBase<BeginPasskeyRegistrationInput, PasskeyCeremonyDto>(input);
