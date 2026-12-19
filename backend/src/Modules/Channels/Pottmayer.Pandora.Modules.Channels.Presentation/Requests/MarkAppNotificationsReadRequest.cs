namespace Pottmayer.Pandora.Modules.Channels.Presentation.Requests;

/// <summary>The notifications to mark as read.</summary>
public sealed record MarkAppNotificationsReadRequest(IReadOnlyList<Guid> Ids);
