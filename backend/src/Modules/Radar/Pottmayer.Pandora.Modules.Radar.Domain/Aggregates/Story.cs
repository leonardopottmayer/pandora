using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>A news story (rdr006, R4): the same news from several sources, grouped by the AI.</summary>
public sealed class Story : AggregateRoot<Guid>
{
    public const int TitleMaxLength = 300;

    public Guid UserId { get; private set; }
    public Guid RadarId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateTimeOffset FirstSeenAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }
    public int ItemCount { get; private set; }

    private Story() { }

    public static Story Start(Guid userId, Guid radarId, string title, DateTimeOffset now)
    {
        var trimmed = title.Trim();
        return new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, RadarId = radarId,
            Title = trimmed.Length > TitleMaxLength ? trimmed[..TitleMaxLength] : trimmed, FirstSeenAt = now, LastSeenAt = now, ItemCount = 1,
        };
    }

    public void Join(DateTimeOffset now) => (LastSeenAt, ItemCount) = (now, ItemCount + 1);
}
