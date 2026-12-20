using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Delivery;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;
using DeliveryRecord = Pottmayer.Pandora.Modules.Radar.Domain.Aggregates.Delivery;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.DeliverItems;

/// <summary>
/// Raises the notifications in the same unit of work that marks the items sent, so an item never goes out twice
/// nor is marked without its message (the outbox carries it to Channels). The briefing's AI call runs before that
/// unit of work, outside any transaction.
/// </summary>
public sealed class DeliverItemsCommandHandler(
    IUnitOfWorkFactory factory,
    IIntegrationEventBus bus,
    RadarFlags flags,
    IEffectiveTimeZoneResolver timeZones,
    IUserPreferencesReader preferences,
    ITextCompletion ai,
    TimeProvider timeProvider)
    : CommandHandlerBase<DeliverItemsCommand, int>
{
    /// <summary>A <c>now</c> item older than this is left to the feed (a source just switched to <c>now</c>).</summary>
    private static readonly TimeSpan NowWindow = TimeSpan.FromDays(1);
    private const int NowPerTick = 50;

    /// <summary>How far under the relevance bar a discovery may be.</summary>
    private const int DiscoveryMargin = 20;

    /// <summary>The briefing reads the last day's best entries, at most this many.</summary>
    private const int BriefingEntries = 30;

    protected override async Task<Result<int>> HandleAsync(DeliverItemsCommand request, CancellationToken ct)
    {
        var aiOn = await flags.IsOnAsync(RadarFeatures.Ai, ct);
        var sent = await SendNowAsync(aiOn, ct);
        if (!await flags.IsOnAsync(RadarFeatures.Digest, ct)) return Ok(sent);

        var radars = await factory.ExecuteAsync(RadarModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IRadarRepository>().ListDeliveringAsync(token), cancellationToken: ct);
        foreach (var radar in radars)
        {
            var zone = await timeZones.ResolveAsync(radar.UserId, ct: ct);
            sent += await SendDigestAsync(radar, zone, aiOn, ct);
            if (radar.Briefing && aiOn) sent += await SendBriefingAsync(radar, zone, ct);
        }
        return Ok(sent);
    }

    private Task<int> SendNowAsync(bool aiOn, CancellationToken ct) =>
        factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
            var now = timeProvider.GetUtcNow();
            var rows = await radarItems.ListNowQueueAsync(now - NowWindow, aiOn, NowPerTick, token);
            if (rows.Count == 0) return 0;
            var radars = (await ctx.AcquireRepository<IRadarRepository>().ListByIdsAsync([.. rows.Select(r => r.RadarItem.RadarId).Distinct()], token))
                .ToDictionary(r => r.Id);
            foreach (var row in rows)
            {
                row.RadarItem.MarkNotified(now);
                await radarItems.UpdateAsync(row.RadarItem, token);
                await bus.PublishAsync(RadarMessages.Now(row, radars[row.RadarItem.RadarId].Name, now), token);
            }
            return rows.Count;
        }, cancellationToken: ct);

    private Task<int> SendDigestAsync(UserRadar radar, TimeZoneInfo zone, bool aiOn, CancellationToken ct) =>
        factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var deliveries = ctx.AcquireRepository<IDeliveryRepository>();
            var now = timeProvider.GetUtcNow();
            if (!DigestSchedule.IsDue(radar, now, zone, await deliveries.LastSentAtAsync(radar.Id, DeliveryRecord.DigestKind, token)))
                return 0;
            var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
            // Extra rows, so stories folding several items still fill the digest.
            var rows = await radarItems.ListDigestAsync(radar.Id, now - DigestSchedule.Window(radar), aiOn, radar.DigestMaxItems * 3, token);
            // R5: a share of the slots goes to items just under the relevance bar, so the radar does not only echo the profile.
            var discoverySlots = aiOn ? radar.DigestMaxItems * radar.DiscoveryShare / 100 : 0;
            var groups = DigestSchedule.Group(rows, radar.DigestMaxItems - discoverySlots).ToList();
            var discovery = discoverySlots == 0 ? []
                : DigestSchedule.Group(await radarItems.ListDiscoveryAsync(radar.Id, now - DigestSchedule.Window(radar), DiscoveryMargin, discoverySlots * 3, token), discoverySlots);
            groups.AddRange(discovery);
            // An empty run is recorded too, so the slot is spent and nothing goes out (§5.2).
            var correlationId = Guid.CreateVersion7();
            var sentRows = groups.SelectMany(g => g).ToList();
            await deliveries.AddAsync(DeliveryRecord.Digest(radar.UserId, radar.Id, [.. sentRows.Select(r => r.RadarItem.Id)], correlationId, now), token);
            if (groups.Count == 0) return 0;
            var discovered = discovery.SelectMany(g => g).Select(r => r.RadarItem.Id).ToHashSet();
            foreach (var row in sentRows)
            {
                if (discovered.Contains(row.RadarItem.Id)) row.RadarItem.MarkDiscovery(now);
                else row.RadarItem.MarkDigested(now);
                await radarItems.UpdateAsync(row.RadarItem, token);
            }
            await bus.PublishAsync(RadarMessages.Digest(radar, groups, correlationId, now), token);
            return 1;
        }, cancellationToken: ct);

    /// <summary>§5.3: at the digest time, every day, the AI writes what happened from the day's best entries.</summary>
    private async Task<int> SendBriefingAsync(UserRadar radar, TimeZoneInfo zone, CancellationToken ct)
    {
        var groups = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var now = timeProvider.GetUtcNow();
            if (!DigestSchedule.IsDue(radar, now, zone,
                    await ctx.AcquireRepository<IDeliveryRepository>().LastSentAtAsync(radar.Id, DeliveryRecord.BriefingKind, token), daily: true))
                return null;
            var rows = await ctx.AcquireRepository<IRadarItemRepository>().ListReadyAsync(radar.Id, now.AddDays(-1), BriefingEntries * 3, token);
            return DigestSchedule.Group(rows, BriefingEntries);
        }, cancellationToken: ct);
        if (groups is null) return 0;

        string? briefing = null;
        if (groups.Count > 0)
        {
            var language = (await preferences.GetAsync(radar.UserId, ct))?.Language ?? "en";
            var answer = await ai.CompleteAsync(radar.UserId, RadarMessages.BriefingInstruction, RadarMessages.BriefingText(groups, language), ct);
            // ponytail: a failed call spends the day's briefing (recorded empty) instead of retrying; the digest still goes.
            briefing = answer.IsSuccess && answer.Value!.Trim() is { Length: > 0 } text ? text[..Math.Min(text.Length, 3000)] : null;
        }

        return await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var now = timeProvider.GetUtcNow();
            var correlationId = Guid.CreateVersion7();
            var ids = briefing is null ? [] : groups.SelectMany(g => g).Select(r => r.RadarItem.Id).ToList();
            await ctx.AcquireRepository<IDeliveryRepository>().AddAsync(DeliveryRecord.Briefing(radar.UserId, radar.Id, ids, correlationId, now), token);
            if (briefing is null) return 0;
            await bus.PublishAsync(RadarMessages.Briefing(radar, briefing, groups, correlationId, now), token);
            return 1;
        }, cancellationToken: ct);
    }
}
