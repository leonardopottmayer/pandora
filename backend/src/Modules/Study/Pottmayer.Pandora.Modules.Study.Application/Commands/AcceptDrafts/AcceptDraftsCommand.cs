using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.AcceptDrafts;

public sealed record AcceptDraftsInput(Guid UserId, Guid TopicId, IReadOnlyList<Guid> CardIds);

/// <summary>Drafts of the topic become active cards, due now as new ones. All or none: a card that is not a draft fails the call.</summary>
[RequiresPermission(StudyPermissions.Cards.Update)]
public sealed class AcceptDraftsCommand(AcceptDraftsInput input) : CommandBase<AcceptDraftsInput, IReadOnlyList<CardDto>>(input);
