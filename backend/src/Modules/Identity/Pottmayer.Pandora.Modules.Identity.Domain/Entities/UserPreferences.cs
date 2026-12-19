using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Entities;

public sealed class UserPreferences : Entity<Guid>, IAuditable
{
    public Guid UserId { get; private set; }
    public AppTheme Theme { get; private set; } = null!;
    public AppLanguage Language { get; private set; } = null!;

    /// <summary>IANA time zone (e.g. "America/Sao_Paulo"). The reference clock for the Agenda.</summary>
    public string TimeZone { get; private set; } = null!;

    /// <summary>First day of the week, for calendar rendering.</summary>
    public DayOfWeek WeekStartsOn { get; private set; }

    public AppPalette Palette { get; private set; } = AppPalette.Default;

    /// <summary>#rrggbb, or null for the palette's own.</summary>
    public string? AccentColor { get; private set; }

    /// <summary>Screen keys of the phone's bottom bar, in order; null for the defaults.</summary>
    public string[]? MobileShortcuts { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private UserPreferences() { }

    internal static UserPreferences Create(
        AppTheme theme, AppLanguage language,
        string timeZone, DayOfWeek weekStartsOn,
        AppPalette palette, string? accentColor, string[]? mobileShortcuts) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Theme = theme,
            Language = language,
            TimeZone = timeZone,
            WeekStartsOn = weekStartsOn,
            Palette = palette,
            AccentColor = accentColor,
            MobileShortcuts = mobileShortcuts,
        };

    public void Update(
        AppTheme theme, AppLanguage language,
        string timeZone, DayOfWeek weekStartsOn,
        AppPalette palette, string? accentColor, string[]? mobileShortcuts)
    {
        Theme = theme;
        Language = language;
        TimeZone = timeZone;
        WeekStartsOn = weekStartsOn;
        Palette = palette;
        AccentColor = accentColor;
        MobileShortcuts = mobileShortcuts;
    }
}
