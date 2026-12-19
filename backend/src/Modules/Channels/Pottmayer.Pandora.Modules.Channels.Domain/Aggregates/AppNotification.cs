using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;

/// <summary>
/// One notification in the bell. A plain one is written once; a process (keyed by
/// <see cref="ProcessKey"/>) is one row that changes in place from start to end, holding only its latest step.
/// </summary>
public sealed class AppNotification : AggregateRoot<Guid>, IAuditable
{
    public Guid UserId { get; private set; }
    public string Category { get; private set; } = string.Empty;

    /// <summary>The process this row follows (<c>career.import:{id}</c>); null for a plain notification.</summary>
    public string? ProcessKey { get; private set; }

    /// <summary>One of <see cref="AppNotificationState"/> for a process; null for a plain notification.</summary>
    public string? State { get; private set; }

    public int? Step { get; private set; }
    public int? Steps { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;

    /// <summary>A path inside the app (<c>/carreira/caixa</c>), or null.</summary>
    public string? Link { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private AppNotification() { }

    public bool IsRead => ReadAt is not null;

    /// <param name="id">The request's correlation id, so a redelivered event finds the row it already wrote.</param>
    public static AppNotification Message(
        Guid id, Guid userId, string category, string title, string body, string? link, TimeProvider timeProvider) =>
        new()
        {
            Id = id,
            UserId = userId,
            Category = category,
            Title = title,
            Body = body,
            Link = link,
            CreatedAt = timeProvider.GetUtcNow(),
        };

    public static AppNotification Process(
        Guid userId, string category, string processKey, string title, string body, string? link, int? steps,
        TimeProvider timeProvider)
    {
        var notification = Message(Guid.CreateVersion7(), userId, category, title, body, link, timeProvider);
        notification.ProcessKey = processKey;
        notification.State = AppNotificationState.Running;
        notification.Steps = steps;
        return notification;
    }

    /// <summary>Starts the process over (a retry of the same work): running again, unread, no step yet.</summary>
    public void Restart(string category, string title, string body, string? link, int? steps)
    {
        Category = category;
        State = AppNotificationState.Running;
        Title = title;
        Body = body;
        Link = link;
        Step = null;
        Steps = steps;
        ReadAt = null;
    }

    /// <summary>The latest step replaces the previous one; the read state does not change.</summary>
    public void Advance(string title, string body, int? step)
    {
        Title = title;
        Body = body;
        Step = step;
    }

    /// <summary>Ends the process and marks it unread, so the bell shows the outcome.</summary>
    public void Finish(bool succeeded, string title, string body, string? link)
    {
        State = succeeded ? AppNotificationState.Done : AppNotificationState.Failed;
        Title = title;
        Body = body;
        Link = link ?? Link;
        ReadAt = null;
    }

    public void MarkRead(DateTimeOffset now) => ReadAt ??= now;
}
