namespace Pottmayer.Pandora.Modules.Radar.Abstractions;

/// <summary>Radar settings bound from <c>Pandora:Radar</c>; every value has a default, so the section is optional.</summary>
public sealed class RadarOptions
{
    public const string SectionName = "Pandora:Radar";

    /// <summary>Days an item is kept when it is not saved and has no feedback.</summary>
    public int RetentionDays { get; set; } = 90;

    /// <summary>Days the full text of an item is kept; the scores and summary stay.</summary>
    public int ContentRetentionDays { get; set; } = 14;

    public RadarYouTubeOptions YouTube { get; set; } = new();

    public RadarAiOptions Ai { get; set; } = new();

    public RadarRedditOptions Reddit { get; set; } = new();
}

/// <summary><c>Pandora:Radar:YouTube</c>: the one Pandora key for YouTube search (D5).</summary>
public sealed class RadarYouTubeOptions
{
    /// <summary>YouTube Data API key; without it, YouTube search is off and following channels still works.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Searches per day across every user (a search costs 100 of the ~10,000 daily units).</summary>
    public int DailySearchLimit { get; set; } = 80;
}

/// <summary><c>Pandora:Radar:Ai</c>: what the scoring may spend per user per day.</summary>
public sealed class RadarAiOptions
{
    public int MaxRelevanceItemsPerDay { get; set; } = 400;

    public int MaxQualityItemsPerDay { get; set; } = 120;

    public int BatchSize { get; set; } = 20;

    /// <summary>The full text is cut to this before it goes to the AI.</summary>
    public int MaxContentChars { get; set; } = 12_000;
}

/// <summary>A Reddit "script" or "web" app (reddit.com/prefs/apps); empty reads anonymously, which Reddit often blocks.</summary>
public sealed class RadarRedditOptions
{
    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }
}
