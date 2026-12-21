using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>A followed source (rdr002): a plugin with its config, fetched every <see cref="IntervalMinutes"/>.</summary>
public sealed class Source : AggregateRoot<Guid>
{
    public const int NameMaxLength = 120;
    public const int DefaultInterval = 60;
    public const int MinInterval = 15;
    public const int MaxInterval = 24 * 60;

    /// <summary>§3.3: after this many failures in a row the source is paused.</summary>
    public const int MaxFailures = 5;

    public Guid UserId { get; private set; }
    public Guid RadarId { get; private set; }
    public string Plugin { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? IconUrl { get; private set; }
    public IReadOnlyDictionary<string, string> Config { get; private set; } = new Dictionary<string, string>();
    public SourceFilters Filters { get; private set; } = SourceFilters.None;
    public string Delivery { get; private set; } = SourceDelivery.Digest;
    public int IntervalMinutes { get; private set; } = DefaultInterval;
    public string Status { get; private set; } = FetchStatus.Active;
    public string? FetchState { get; private set; }
    public DateTimeOffset? LastFetchedAt { get; private set; }
    public string? LastError { get; private set; }
    public int FailureCount { get; private set; }

    /// <summary>§3.3: items published before this are the source's archive and are skipped.</summary>
    public DateTimeOffset? FirstFetchedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Source() { }

    public static Result<Source> Create(
        Guid userId, Guid radarId, string plugin, string name, string? iconUrl, IReadOnlyDictionary<string, string> config,
        SourceFilters? filters, string delivery, int intervalMinutes, TimeProvider timeProvider)
    {
        var source = new Source
        {
            Id = Guid.CreateVersion7(), UserId = userId, RadarId = radarId, Plugin = plugin, IconUrl = iconUrl, Config = config,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        return source.Apply(name, filters ?? SourceFilters.None, delivery, intervalMinutes)
            ? Result<Source>.Success(source)
            : Result<Source>.Failure([RadarErrors.InvalidSource]);
    }

    public Result<Source> Update(Guid radarId, string name, SourceFilters filters, string delivery, int intervalMinutes, bool paused, TimeProvider timeProvider)
    {
        if (!Apply(name, filters, delivery, intervalMinutes)) return Result<Source>.Failure([RadarErrors.InvalidSource]);
        RadarId = radarId;
        if (paused) Status = FetchStatus.Paused;
        else if (Status == FetchStatus.Paused)
        {
            // Resuming clears the failures, so a source paused by errors gets 5 new tries.
            Status = FetchStatus.Active;
            FailureCount = 0;
        }
        UpdatedAt = timeProvider.GetUtcNow();
        return Result<Source>.Success(this);
    }

    public bool IsDue(DateTimeOffset now) =>
        Status != FetchStatus.Paused && (LastFetchedAt is null || LastFetchedAt.Value.AddMinutes(IntervalMinutes) <= now);

    public void RecordSuccess(string? state, DateTimeOffset now)
    {
        FetchState = state;
        FirstFetchedAt ??= now;
        LastFetchedAt = now;
        LastError = null;
        FailureCount = 0;
        if (Status == FetchStatus.Failing) Status = FetchStatus.Active;
    }

    public void RecordFailure(string error, DateTimeOffset now)
    {
        LastFetchedAt = now;
        LastError = error.Length > 500 ? error[..500] : error;
        FailureCount++;
        Status = FailureCount >= MaxFailures ? FetchStatus.Paused : FetchStatus.Failing;
    }

    private bool Apply(string name, SourceFilters filters, string delivery, int intervalMinutes)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > NameMaxLength || !SourceDelivery.IsSupported(delivery)
            || intervalMinutes is < MinInterval or > MaxInterval || !filters.IsValid)
            return false;
        Name = trimmed;
        Filters = filters;
        Delivery = delivery;
        IntervalMinutes = intervalMinutes;
        return true;
    }
}
