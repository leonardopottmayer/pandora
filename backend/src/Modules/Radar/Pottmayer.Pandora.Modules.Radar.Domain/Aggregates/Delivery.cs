using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>A digest (or briefing) a radar sent (rdr007). An empty one marks a run that had nothing to send.</summary>
public sealed class Delivery : AggregateRoot<Guid>
{
    public const string DigestKind = "digest";
    public const string BriefingKind = "briefing";

    public Guid UserId { get; private set; }
    public Guid RadarId { get; private set; }
    public string Kind { get; private set; } = DigestKind;
    public DateTimeOffset SentAt { get; private set; }
    public Guid[] RadarItemIds { get; private set; } = [];
    public Guid? CorrelationId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Delivery() { }

    public static Delivery Digest(Guid userId, Guid radarId, IReadOnlyList<Guid> radarItemIds, Guid? correlationId, DateTimeOffset now) =>
        Of(DigestKind, userId, radarId, radarItemIds, correlationId, now);

    public static Delivery Briefing(Guid userId, Guid radarId, IReadOnlyList<Guid> radarItemIds, Guid? correlationId, DateTimeOffset now) =>
        Of(BriefingKind, userId, radarId, radarItemIds, correlationId, now);

    private static Delivery Of(string kind, Guid userId, Guid radarId, IReadOnlyList<Guid> radarItemIds, Guid? correlationId, DateTimeOffset now) =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, RadarId = radarId, Kind = kind, SentAt = now, RadarItemIds = [.. radarItemIds],
            CorrelationId = correlationId, CreatedAt = now,
        };
}
