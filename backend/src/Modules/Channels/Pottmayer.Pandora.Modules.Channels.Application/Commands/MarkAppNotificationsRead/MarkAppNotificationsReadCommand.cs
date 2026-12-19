using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.Commands.MarkAppNotificationsRead;

/// <param name="Ids">The notifications to mark; null marks all of the user's.</param>
public sealed record MarkAppNotificationsReadInput(Guid UserId, IReadOnlyList<Guid>? Ids);

/// <summary>Marks notifications of the bell as read and answers the unread count left.</summary>
[RequiresPermission(ChannelsPermissions.Notifications.Update)]
public sealed class MarkAppNotificationsReadCommand(MarkAppNotificationsReadInput input)
    : CommandBase<MarkAppNotificationsReadInput, int>(input);
