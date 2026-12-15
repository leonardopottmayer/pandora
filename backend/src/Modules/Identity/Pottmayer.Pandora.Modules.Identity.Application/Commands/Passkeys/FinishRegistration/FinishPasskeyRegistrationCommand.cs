using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.FinishRegistration;

public sealed record FinishPasskeyRegistrationInput(Guid UserId, string CeremonyId, string ResponseJson, string Name);

public sealed class FinishPasskeyRegistrationCommand(FinishPasskeyRegistrationInput input)
    : CommandBase<FinishPasskeyRegistrationInput, PasskeyDto>(input);
