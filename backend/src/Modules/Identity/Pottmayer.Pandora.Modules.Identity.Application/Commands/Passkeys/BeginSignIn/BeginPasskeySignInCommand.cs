using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.BeginSignIn;

public sealed record BeginPasskeySignInInput();

public sealed class BeginPasskeySignInCommand(BeginPasskeySignInInput input)
    : CommandBase<BeginPasskeySignInInput, PasskeyCeremonyDto>(input);
