using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.DiscardDrafts;

public sealed record DiscardDraftsInput(Guid UserId, Guid TopicId, IReadOnlyList<Guid> CardIds);

/// <summary>Deletes drafts of the topic. All or none: a card that is not a draft fails the call. Returns how many were deleted.</summary>
[RequiresPermission(StudyPermissions.Cards.Delete)]
public sealed class DiscardDraftsCommand(DiscardDraftsInput input) : CommandBase<DiscardDraftsInput, int>(input);
