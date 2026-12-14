using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.MarkPagesSeen;

/// <param name="PageIds">Pages of the topic's sources; others are ignored.</param>
public sealed record MarkPagesSeenInput(Guid UserId, Guid TopicId, IReadOnlyList<Guid> PageIds);

/// <summary>The pages stop showing as changed until they change again. Returns how many were marked.</summary>
[RequiresPermission(StudyPermissions.Topics.Update)]
public sealed class MarkPagesSeenCommand(MarkPagesSeenInput input) : CommandBase<MarkPagesSeenInput, int>(input);
