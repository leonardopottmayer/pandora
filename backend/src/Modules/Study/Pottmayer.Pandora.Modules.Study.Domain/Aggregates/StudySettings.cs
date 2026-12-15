using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>
/// The user's Study settings (stu007): the daily reminder and the limits a new topic starts with. A user
/// without a row has <see cref="Defaults"/>.
/// </summary>
public sealed class StudySettings
{
    public static readonly TimeOnly DefaultReminderTime = new(8, 0);

    /// <summary>How late a reminder still goes out (the server was down at the time); later, the day is skipped.</summary>
    public static readonly TimeSpan ReminderGrace = TimeSpan.FromMinutes(30);

    public Guid UserId { get; private set; }
    public bool ReminderEnabled { get; private set; }
    /// <summary>Local time in the user's zone.</summary>
    public TimeOnly ReminderTime { get; private set; }
    public int DefaultNewCardsPerDay { get; private set; }
    public int DefaultReviewsPerDay { get; private set; }
    /// <summary>The slot of the last reminder handled, sent or not, so a day is never handled twice.</summary>
    public DateTimeOffset? LastRemindedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private StudySettings() { }

    public static StudySettings Defaults(Guid userId, TimeProvider time) => new()
    {
        UserId = userId, ReminderTime = DefaultReminderTime,
        DefaultNewCardsPerDay = Topic.DefaultNewCardsPerDay, DefaultReviewsPerDay = Topic.DefaultReviewsPerDay,
        CreatedAt = time.GetUtcNow(), UpdatedAt = time.GetUtcNow(),
    };

    public Result Update(bool reminderEnabled, TimeOnly reminderTime, int newCardsPerDay, int reviewsPerDay, TimeProvider time)
    {
        if (newCardsPerDay is < 0 or > 1_000 || reviewsPerDay is < 0 or > 10_000)
            return Result.Failure([StudyErrors.InvalidSettings]);

        // A reminder moved to later today still goes out today.
        if (reminderTime != ReminderTime) LastRemindedAt = null;
        ReminderEnabled = reminderEnabled;
        ReminderTime = new TimeOnly(reminderTime.Hour, reminderTime.Minute);
        DefaultNewCardsPerDay = newCardsPerDay;
        DefaultReviewsPerDay = reviewsPerDay;
        UpdatedAt = time.GetUtcNow();
        return Result.Success();
    }

    /// <summary>Today's reminder slot when it is due now: passed by at most <see cref="ReminderGrace"/> and not handled yet.</summary>
    public DateTimeOffset? DueReminder(DateTimeOffset now, TimeZoneInfo zone)
    {
        if (!ReminderEnabled) return null;

        var wall = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime).ToDateTime(ReminderTime);
        if (zone.IsInvalidTime(wall)) return null;
        var slot = new DateTimeOffset(wall, zone.GetUtcOffset(wall));
        if (slot > now || now - slot > ReminderGrace || slot <= LastRemindedAt) return null;
        return slot;
    }

    public void MarkReminded(DateTimeOffset slot) => LastRemindedAt = slot;
}
