using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.SignIn;

public sealed record PasskeySignInInput(string CeremonyId, string ResponseJson);

public sealed class PasskeySignInCommand(PasskeySignInInput input)
    : CommandBase<PasskeySignInInput, TokenDto>(input);
