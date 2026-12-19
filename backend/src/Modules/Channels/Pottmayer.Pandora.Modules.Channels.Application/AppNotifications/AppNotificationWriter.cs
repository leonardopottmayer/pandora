using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.Dtos;
using Pottmayer.Pandora.Modules.Channels.Application.Enqueue;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;

/// <summary>
/// Writes the bell's rows: renders the template's <c>app</c> variant (first line the title, the rest the
/// body) in the user's language, saves it and pushes the change to the open tabs.
/// </summary>
public sealed class AppNotificationWriter(
    IUnitOfWorkFactory factory,
    INotificationTemplateRenderer renderer,
    IUserPreferencesReader preferences,
    AppNotificationPush push,
    TimeProvider timeProvider)
{
    /// <summary>A plain notification. Writing the same <paramref name="correlationId"/> twice keeps the first.</summary>
    public async Task WriteMessageAsync(
        Guid userId, string category, string templateKey, string? locale, IReadOnlyDictionary<string, string> payload,
        Guid correlationId, CancellationToken ct)
    {
        var content = await RenderAsync(userId, templateKey, locale, payload, ct);
        await SaveAsync(userId, async (repo, token) =>
        {
            if (await repo.FindByIdForUserAsync(correlationId, userId, token) is not null)
                return null;

            var notification = AppNotification.Message(
                correlationId, userId, category, content.Subject, content.Body, null, timeProvider);
            await repo.AddAsync(notification, token);
            return notification;
        }, ct);
    }

    /// <summary>Creates the process's row, or starts the existing one over.</summary>
    public async Task StartProcessAsync(
        Guid userId, string category, string processKey, string templateKey, IReadOnlyDictionary<string, string> payload,
        string? link, int? steps, CancellationToken ct)
    {
        var content = await RenderAsync(userId, templateKey, null, payload, ct);
        await SaveAsync(userId, async (repo, token) =>
        {
            var existing = await repo.FindByProcessKeyAsync(userId, processKey, token);
            if (existing is null)
            {
                var notification = AppNotification.Process(
                    userId, category, processKey, content.Subject, content.Body, link, steps, timeProvider);
                await repo.AddAsync(notification, token);
                return notification;
            }

            existing.Restart(category, content.Subject, content.Body, link, steps);
            await repo.UpdateAsync(existing, token);
            return existing;
        }, ct);
    }

    /// <summary>Applies <paramref name="change"/> to the process's row and returns it; a process never started is ignored (null).</summary>
    public async Task<AppNotification?> UpdateProcessAsync(
        Guid userId, string processKey, string templateKey, IReadOnlyDictionary<string, string> payload,
        Action<AppNotification, NotificationContent> change, CancellationToken ct)
    {
        var content = await RenderAsync(userId, templateKey, null, payload, ct);
        return await SaveAsync(userId, async (repo, token) =>
        {
            var existing = await repo.FindByProcessKeyAsync(userId, processKey, token);
            if (existing is null)
                return null;

            change(existing, content);
            await repo.UpdateAsync(existing, token);
            return existing;
        }, ct);
    }

    private async Task<NotificationContent> RenderAsync(
        Guid userId, string templateKey, string? locale, IReadOnlyDictionary<string, string> payload, CancellationToken ct)
    {
        locale ??= (await preferences.GetAsync(userId, ct))?.Language;
        return renderer.Render(TemplateKey.Create(templateKey), Channel.App, Locale.Normalize(locale), payload);
    }

    private async Task<AppNotification?> SaveAsync(
        Guid userId, Func<IAppNotificationRepository, CancellationToken, Task<AppNotification?>> write, CancellationToken ct)
    {
        var notification = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, (context, token) =>
            write(context.AcquireRepository<IAppNotificationRepository>(), token), cancellationToken: ct);
        if (notification is null)
            return null;

        // Counted after the write is committed, so the count includes it.
        var unread = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, (context, token) =>
            context.AcquireRepository<IAppNotificationRepository>().CountUnreadAsync(userId, token), cancellationToken: ct);
        await push.ChangedAsync(userId, AppNotificationDto.From(notification), unread, ct);
        return notification;
    }
}
