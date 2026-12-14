using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.DeleteCard;

public sealed record DeleteCardInput(Guid UserId, Guid CardId);

/// <summary>Deletes the card with its schedule and review log; archiving keeps them.</summary>
[RequiresPermission(StudyPermissions.Cards.Delete)]
public sealed class DeleteCardCommand(DeleteCardInput input) : CommandBase<DeleteCardInput, bool>(input);
