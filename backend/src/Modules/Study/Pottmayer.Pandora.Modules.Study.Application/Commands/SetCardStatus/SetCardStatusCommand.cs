using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.SetCardStatus;

/// <param name="Status">active, suspended (out of Today for now) or archived (kept, never shown).</param>
public sealed record SetCardStatusInput(Guid UserId, Guid CardId, string Status);

[RequiresPermission(StudyPermissions.Cards.Update)]
public sealed class SetCardStatusCommand(SetCardStatusInput input) : CommandBase<SetCardStatusInput, CardDto>(input);
