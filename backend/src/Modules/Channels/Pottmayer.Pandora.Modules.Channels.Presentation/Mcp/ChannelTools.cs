using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.CreateChannelLink;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.MarkAppNotificationsRead;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.SendTestNotification;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.SetNotificationPreference;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.SetNotificationSettings;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.UnlinkChannel;
using Pottmayer.Pandora.Modules.Channels.Application.Dtos;
using Pottmayer.Pandora.Modules.Channels.Application.Queries.GetAppNotifications;
using Pottmayer.Pandora.Modules.Channels.Application.Queries.GetDeliveryHistory;
using Pottmayer.Pandora.Modules.Channels.Application.Queries.GetNotificationPreferences;
using Pottmayer.Pandora.Modules.Channels.Application.Queries.GetNotificationSettings;
using Pottmayer.Pandora.Modules.Channels.Application.Queries.GetUserChannels;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Channels.Presentation.Mcp;

/// <summary>Where the user's notifications go (Telegram, email, the bell) and what went out, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class ChannelTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Channel = "telegram, email or app (the bell inside Pandora).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "channels_list_channels", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's notification addresses per channel, linked or disabled.")]
    [RequiresPermission(ChannelsPermissions.Channels.Read)]
    public async Task<IReadOnlyList<UserChannelDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetUserChannelsQuery(new GetUserChannelsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "channels_link_channel", OpenWorld = false, UseStructuredContent = true)]
    [Description("Starts linking a channel: answers the link the user must open (a Telegram deep link) to finish it.")]
    [RequiresPermission(ChannelsPermissions.Channels.Create)]
    public async Task<ChannelLinkDto> LinkAsync([Description(Channel)] string channel, CancellationToken ct = default) =>
        (await sender.Send(new CreateChannelLinkCommand(
            new CreateChannelLinkInput(UserId, channel, CultureInfo.CurrentUICulture.Name)), ct)).Unwrap();

    [McpServerTool(Name = "channels_unlink_channel", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Forgets the user's address on a channel; nothing is sent there anymore.")]
    [RequiresPermission(ChannelsPermissions.Channels.Delete)]
    public async Task<bool> UnlinkAsync([Description(Channel)] string channel, CancellationToken ct = default) =>
        (await sender.Send(new UnlinkChannelCommand(new UnlinkChannelInput(UserId, channel)), ct)).Unwrap();

    [McpServerTool(Name = "channels_send_test", OpenWorld = true, UseStructuredContent = true)]
    [Description("Sends a test message to the user's own address on a channel.")]
    [RequiresPermission(ChannelsPermissions.Channels.Test)]
    public async Task<bool> SendTestAsync([Description(Channel)] string channel, CancellationToken ct = default) =>
        (await sender.Send(new SendTestNotificationCommand(new SendTestNotificationInput(UserId, channel)), ct)).Unwrap();

    [McpServerTool(Name = "channels_list_notifications", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's notification history, newest first: what went out, on which channel and whether it was delivered.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Read)]
    public async Task<IReadOnlyList<NotificationHistoryDto>> HistoryAsync(
        string? status = null, [Description(Channel)] string? channel = null, string? category = null,
        DateTimeOffset? from = null, DateTimeOffset? to = null, int skip = 0, int take = 50, CancellationToken ct = default) =>
        (await sender.Send(new GetDeliveryHistoryQuery(
            new GetDeliveryHistoryInput(UserId, status, channel, category, from, to, skip, take)), ct)).Unwrap();

    [McpServerTool(Name = "channels_list_preferences", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The channels each notification category goes out on.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Read)]
    public async Task<IReadOnlyList<NotificationPreferenceDto>> PreferencesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetNotificationPreferencesQuery(new GetNotificationPreferencesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "channels_set_preference", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets the channels a notification category goes out on; an empty list mutes it. Categories come from channels_list_preferences.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Update)]
    public async Task<bool> SetPreferenceAsync(string category, IReadOnlyList<string> channels, CancellationToken ct = default) =>
        (await sender.Send(new SetNotificationPreferenceCommand(
            new SetNotificationPreferenceInput(UserId, category, channels)), ct)).Unwrap();

    [McpServerTool(Name = "channels_get_settings", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's quiet hours.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Read)]
    public async Task<NotificationSettingsDto> SettingsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetNotificationSettingsQuery(new GetNotificationSettingsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "channels_set_quiet_hours", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets the user's quiet hours; enabled=false clears them.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Update)]
    public async Task<bool> SetQuietHoursAsync(
        bool enabled,
        [Description("HH:mm in the user's time zone.")] string? start = null,
        [Description("HH:mm in the user's time zone.")] string? end = null,
        [Description("suppress (drop what falls in the window) or deliver-anyway.")] string? behaviour = null,
        CancellationToken ct = default) =>
        (await sender.Send(new SetNotificationSettingsCommand(
            new SetNotificationSettingsInput(UserId, enabled, start, end, behaviour)), ct)).Unwrap();

    [McpServerTool(Name = "channels_list_app_notifications", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The notifications in the user's bell inside Pandora, newest first, with the unread count. A process (an import) is one notification with a state: running, done or failed.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Read)]
    public async Task<AppNotificationPageDto> AppNotificationsAsync(
        [Description("Only notifications created before this instant: the last one's createdAt, for the next page.")] DateTimeOffset? before = null,
        int take = 20,
        CancellationToken ct = default) =>
        (await sender.Send(new GetAppNotificationsQuery(new GetAppNotificationsInput(UserId, before, take)), ct)).Unwrap();

    [McpServerTool(Name = "channels_mark_app_notifications_read", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Marks notifications of the user's bell as read; without ids, all of them. Answers the unread count left.")]
    [RequiresPermission(ChannelsPermissions.Notifications.Update)]
    public async Task<int> MarkAppNotificationsReadAsync(IReadOnlyList<Guid>? ids = null, CancellationToken ct = default) =>
        (await sender.Send(new MarkAppNotificationsReadCommand(new MarkAppNotificationsReadInput(UserId, ids)), ct)).Unwrap();
}
