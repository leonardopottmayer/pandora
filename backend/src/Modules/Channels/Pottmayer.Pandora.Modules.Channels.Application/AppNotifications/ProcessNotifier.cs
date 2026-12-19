using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.Enqueue;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;

/// <summary>The bell's side of <see cref="IProcessNotifier"/>; the end also goes out on email/Telegram.</summary>
public sealed class ProcessNotifier(
    AppNotificationWriter appNotifications,
    DeliveryTargets deliveryTargets,
    NotificationEnqueuer enqueuer,
    IOptions<ChannelsOptions> options) : IProcessNotifier
{
    public Task StartAsync(
        Guid userId, string category, string processKey, string templateKey, IReadOnlyDictionary<string, string> payload,
        string? link = null, int? steps = null, CancellationToken ct = default) =>
        appNotifications.StartProcessAsync(userId, category, processKey, templateKey, payload, link, steps, ct);

    public Task StepAsync(
        Guid userId, string processKey, string templateKey, IReadOnlyDictionary<string, string> payload,
        int? step = null, CancellationToken ct = default) =>
        appNotifications.UpdateProcessAsync(userId, processKey, templateKey, payload,
            (row, content) => row.Advance(content.Subject, content.Body, step), ct);

    public async Task FinishAsync(
        Guid userId, string processKey, bool succeeded, string templateKey, IReadOnlyDictionary<string, string> payload,
        string? link = null, CancellationToken ct = default)
    {
        var row = await appNotifications.UpdateProcessAsync(userId, processKey, templateKey, payload,
            (row, content) => row.Finish(succeeded, content.Subject, content.Body, link), ct);
        if (row is null)
            return;

        // The bell already holds the end; email and Telegram follow the category's preference and quiet hours.
        var targets = (await deliveryTargets.ResolveAsync(userId, row.Category, null, ct))
            .Where(t => t.Channel != Channel.App)
            .ToList();
        if (targets.Count == 0)
            return;

        var outbound = new Dictionary<string, string>(payload)
        {
            ["link"] = row.Link is null ? string.Empty : options.Value.AppBaseUrl.TrimEnd('/') + row.Link,
        };
        var groupId = Guid.CreateVersion7();
        var correlationId = Guid.CreateVersion7();
        foreach (var target in targets)
        {
            await enqueuer.EnqueueAsync(
                target.Channel, target.Address, TemplateKey.Create(templateKey), Locale.Normalize(target.Locale),
                outbound, correlationId, groupId: groupId, userId: userId, category: row.Category, ct: ct);
        }
    }
}
