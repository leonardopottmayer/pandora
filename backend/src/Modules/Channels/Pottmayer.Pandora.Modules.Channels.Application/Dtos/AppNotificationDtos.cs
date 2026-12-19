using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Channels.Application.Dtos;

/// <summary>One notification in the bell.</summary>
public sealed record AppNotificationDto(
    Guid Id,
    string Category,
    string? ProcessKey,
    string? State,
    int? Step,
    int? Steps,
    string Title,
    string Body,
    string? Link,
    bool Read,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    public static AppNotificationDto From(AppNotification n) => new(
        n.Id, n.Category, n.ProcessKey, n.State, n.Step, n.Steps, n.Title, n.Body, n.Link, n.IsRead, n.CreatedAt, n.UpdatedAt);
}

/// <summary>A page of the bell, with the unread count of all of the user's notifications.</summary>
public sealed record AppNotificationPageDto(IReadOnlyList<AppNotificationDto> Items, int Unread);
