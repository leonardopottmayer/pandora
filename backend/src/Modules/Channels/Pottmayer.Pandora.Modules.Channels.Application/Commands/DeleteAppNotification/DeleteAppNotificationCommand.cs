using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.Commands.DeleteAppNotification;

public sealed record DeleteAppNotificationInput(Guid UserId, Guid Id);

/// <summary>Deletes one notification of the bell and answers the unread count left.</summary>
[RequiresPermission(ChannelsPermissions.Notifications.Update)]
public sealed class DeleteAppNotificationCommand(DeleteAppNotificationInput input)
    : CommandBase<DeleteAppNotificationInput, int>(input);
