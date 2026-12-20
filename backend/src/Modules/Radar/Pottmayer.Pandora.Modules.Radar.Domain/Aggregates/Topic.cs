using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>
/// A search topic (rdr003, R4): a query run in several search plugins every <see cref="IntervalMinutes"/>. Its items
/// join the radar like a source's. <see cref="FetchState"/> is a JSON object of each plugin's own state.
/// </summary>
public sealed class Topic : AggregateRoot<Guid>
{
    public const int QueryMaxLength = 200;
    public const int DefaultInterval = 180;
    public const int MinInterval = 60;
    public const int MaxInterval = 24 * 60;

    public Guid UserId { get; private set; }
    public Guid RadarId { get; private set; }
    public string Query { get; private set; } = string.Empty;
    public string? Language { get; private set; }
    public string[] Plugins { get; private set; } = [];
    public SourceFilters Filters { get; private set; } = SourceFilters.None;
    public string Delivery { get; private set; } = SourceDelivery.Digest;
    public int IntervalMinutes { get; private set; } = DefaultInterval;
    public string Status { get; private set; } = FetchStatus.Active;
    public string? FetchState { get; private set; }
    public DateTimeOffset? LastFetchedAt { get; private set; }
    public string? LastError { get; private set; }
    public int FailureCount { get; private set; }
    public DateTimeOffset? FirstFetchedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Topic() { }

    /// <param name="plugins">Search plugin keys, already checked by the caller against the registered plugins.</param>
    public static Result<Topic> Create(
        Guid userId, Guid radarId, string query, string? language, IReadOnlyCollection<string> plugins, SourceFilters? filters,
        string delivery, int intervalMinutes, TimeProvider timeProvider)
    {
        var topic = new Topic { Id = Guid.CreateVersion7(), UserId = userId, RadarId = radarId, CreatedAt = timeProvider.GetUtcNow() };
        return topic.Apply(query, language, plugins, filters ?? SourceFilters.None, delivery, intervalMinutes)
            ? Result<Topic>.Success(topic)
            : Result<Topic>.Failure([RadarErrors.InvalidTopic]);
    }

    public Result<Topic> Update(
        Guid radarId, string query, string? language, IReadOnlyCollection<string> plugins, SourceFilters filters, string delivery,
        int intervalMinutes, bool paused, TimeProvider timeProvider)
    {
        if (!Apply(query, language, plugins, filters, delivery, intervalMinutes)) return Result<Topic>.Failure([RadarErrors.InvalidTopic]);
        RadarId = radarId;
        if (paused) Status = FetchStatus.Paused;
        else if (Status == FetchStatus.Paused)
        {
            Status = FetchStatus.Active;
            FailureCount = 0;
        }
        UpdatedAt = timeProvider.GetUtcNow();
        return Result<Topic>.Success(this);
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
        Status = FailureCount >= Source.MaxFailures ? FetchStatus.Paused : FetchStatus.Failing;
    }

    private bool Apply(string query, string? language, IReadOnlyCollection<string> plugins, SourceFilters filters, string delivery, int intervalMinutes)
    {
        var trimmed = query?.Trim();
        var lang = string.IsNullOrWhiteSpace(language) ? null : language.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > QueryMaxLength || lang is { Length: > 10 } || plugins.Count == 0
            || !SourceDelivery.IsSupported(delivery) || intervalMinutes is < MinInterval or > MaxInterval || !filters.IsValid)
            return false;
        Query = trimmed;
        Language = lang;
        Plugins = [.. plugins.Distinct()];
        Filters = filters;
        Delivery = delivery;
        IntervalMinutes = intervalMinutes;
        return true;
    }
}
