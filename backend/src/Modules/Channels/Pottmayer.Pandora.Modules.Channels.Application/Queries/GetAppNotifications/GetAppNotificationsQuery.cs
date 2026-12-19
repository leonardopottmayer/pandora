using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.Queries.GetAppNotifications;

/// <param name="Before">Only notifications created before this instant: the next page after the last one shown.</param>
public sealed record GetAppNotificationsInput(Guid UserId, DateTimeOffset? Before, int Take);

/// <summary>A page of the user's bell, newest first, with the unread count.</summary>
[RequiresPermission(ChannelsPermissions.Notifications.Read)]
public sealed class GetAppNotificationsQuery(GetAppNotificationsInput input)
    : QueryBase<GetAppNotificationsInput, AppNotificationPageDto>(input);
