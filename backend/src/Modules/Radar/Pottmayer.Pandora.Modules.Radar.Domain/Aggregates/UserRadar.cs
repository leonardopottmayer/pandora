using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>
/// A radar (rdr001): a set of sources and topics with its own interest profile, thresholds and digest (D2).
/// </summary>
public sealed class UserRadar : AggregateRoot<Guid>
{
    public const int NameMaxLength = 60;
    public const int IconMaxLength = 30;
    public const int ProfileMaxLength = 2000;
    public const int MaxWords = 30;
    public const int WordMaxLength = 40;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Icon { get; private set; }
    public string? Color { get; private set; }
    public int Position { get; private set; }

    /// <summary>Free text the relevance step reads (§4.2).</summary>
    public string? InterestProfile { get; private set; }

    /// <summary>Words that put an item in the digest whatever its score (§4.1).</summary>
    public string[] MustHave { get; private set; } = [];

    /// <summary>Words that filter an item out before any AI (§4.1).</summary>
    public string[] Blocked { get; private set; } = [];

    public int MinRelevance { get; private set; } = 60;
    public int MinQuality { get; private set; } = 60;
    public bool GroupStories { get; private set; }
    public bool Briefing { get; private set; }
    public string DigestFrequency { get; private set; } = Values.DigestFrequency.Daily;
    public TimeOnly DigestTime { get; private set; } = new(8, 0);
    public short DigestWeekday { get; private set; } = 1;
    public int DigestMaxItems { get; private set; } = 10;
    public int DiscoveryShare { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private UserRadar() { }

    public static Result<UserRadar> Create(Guid userId, RadarSettings settings, int position, TimeProvider timeProvider)
    {
        var radar = new UserRadar { Id = Guid.CreateVersion7(), UserId = userId, Position = position, CreatedAt = timeProvider.GetUtcNow() };
        return radar.Apply(settings) ? Result<UserRadar>.Success(radar) : Result<UserRadar>.Failure([RadarErrors.InvalidRadar]);
    }

    public Result<UserRadar> Update(RadarSettings settings, TimeProvider timeProvider)
    {
        if (!Apply(settings)) return Result<UserRadar>.Failure([RadarErrors.InvalidRadar]);
        UpdatedAt = timeProvider.GetUtcNow();
        return Result<UserRadar>.Success(this);
    }

    public void Archive(TimeProvider timeProvider) => ArchivedAt ??= timeProvider.GetUtcNow();

    /// <summary>Whether a text (title and excerpt) has one of the words, case and accents as typed.</summary>
    public static string? FindWord(IEnumerable<string> words, string text) =>
        words.FirstOrDefault(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));

    private bool Apply(RadarSettings s)
    {
        var name = s.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > NameMaxLength) return false;
        if (s.Icon is { Length: > IconMaxLength } || (s.Color is { } c && c.Length != 7)) return false;
        if (s.InterestProfile is { Length: > ProfileMaxLength }) return false;
        if (!InRange(s.MinRelevance, 0, 100) || !InRange(s.MinQuality, 0, 100) || !InRange(s.DigestMaxItems, 1, 50)
            || !InRange(s.DiscoveryShare, 0, 50) || !InRange(s.DigestWeekday, 0, 6) || !Values.DigestFrequency.IsSupported(s.DigestFrequency))
            return false;
        var mustHave = Words(s.MustHave);
        var blocked = Words(s.Blocked);
        if (mustHave is null || blocked is null) return false;

        Name = name;
        Icon = Blank(s.Icon);
        Color = Blank(s.Color);
        InterestProfile = Blank(s.InterestProfile);
        MustHave = mustHave;
        Blocked = blocked;
        MinRelevance = s.MinRelevance;
        MinQuality = s.MinQuality;
        GroupStories = s.GroupStories;
        Briefing = s.Briefing;
        DigestFrequency = s.DigestFrequency;
        DigestTime = s.DigestTime;
        DigestWeekday = s.DigestWeekday;
        DigestMaxItems = s.DigestMaxItems;
        DiscoveryShare = s.DiscoveryShare;
        return true;
    }

    private static string[]? Words(IReadOnlyList<string>? words)
    {
        var clean = (words ?? []).Select(w => w.Trim()).Where(w => w.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return clean.Length > MaxWords || clean.Any(w => w.Length > WordMaxLength) ? null : clean;
    }

    private static bool InRange(int value, int min, int max) => value >= min && value <= max;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
