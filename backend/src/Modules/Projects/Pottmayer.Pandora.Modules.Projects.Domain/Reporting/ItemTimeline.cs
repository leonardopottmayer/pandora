using System.Globalization;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Reporting;

/// <summary>What a report reads of an item on one day: the values after the last revision of that day.</summary>
public sealed record ItemDay(
    bool Exists, string? TypeName, StateCategory Category, string? IterationPath, string? ReleaseName,
    decimal? StoryPoints, decimal? RemainingWork, decimal? CompletedWork);

/// <summary>
/// An item's values replayed from its history (ADR 0007), day by day in one time zone. The value before the first
/// revision that touches a field is that revision's old value; a field the history never touches keeps its current
/// value. A state is recorded by name and reads as the category of that state in the type of the same day.
/// </summary>
public sealed class ItemTimeline
{
    private static readonly string[] Tracked = ["type", "state", "iteration", "release", "storyPoints", "remainingWork", "completedWork"];

    private readonly List<(DateOnly Day, ItemDay Values)> _points;

    public WorkItem Item { get; }
    public DateOnly CreatedOn { get; }

    private ItemTimeline(WorkItem item, DateOnly createdOn, List<(DateOnly, ItemDay)> points) =>
        (Item, CreatedOn, _points) = (item, createdOn, points);

    /// <param name="revisions">The item's revisions, in any order.</param>
    /// <param name="types">The project's types now: a recorded type or state name is looked up among them.</param>
    public static ItemTimeline Build(
        WorkItem item, IEnumerable<ItemRevision> revisions, IReadOnlyList<ItemType> types,
        string? iterationPath, string? releaseName, TimeZoneInfo zone)
    {
        var currentType = types.FirstOrDefault(t => t.Id == item.ItemTypeId);
        var current = new Dictionary<string, string?>
        {
            ["type"] = currentType?.Name,
            ["state"] = currentType?.FindState(item.StateId)?.Name,
            ["iteration"] = iterationPath,
            ["release"] = releaseName,
            ["storyPoints"] = Number(item.StoryPoints),
            ["remainingWork"] = Number(item.RemainingWork),
            ["completedWork"] = Number(item.CompletedWork),
        };

        var ordered = revisions.OrderBy(r => r.ChangedAt)
            .Select(r => (Day: DayOf(r.ChangedAt, zone), Changes: r.ReadChanges().Where(c => Tracked.Contains(c.Field)).ToList()))
            .ToList();

        // Start from the current values and walk back: each field's first recorded old value is what it was at creation.
        var values = new Dictionary<string, string?>(current);
        foreach (var field in Tracked)
            if (ordered.SelectMany(r => r.Changes).FirstOrDefault(c => c.Field == field) is { } first)
                values[field] = first.Old;

        var createdOn = DayOf(item.CreatedAt, zone);
        var points = new List<(DateOnly, ItemDay)> { (createdOn, Read(values, types, currentType)) };
        foreach (var (day, changes) in ordered)
        {
            if (changes.Count == 0) continue;
            foreach (var change in changes) values[change.Field] = change.New;
            points.Add((day < createdOn ? createdOn : day, Read(values, types, currentType)));
        }
        return new ItemTimeline(item, createdOn, points);
    }

    /// <summary>The item at the end of <paramref name="day"/>; <see cref="ItemDay.Exists"/> is false before it was created.</summary>
    public ItemDay At(DateOnly day)
    {
        if (day < CreatedOn) return _points[0].Values with { Exists = false };
        var found = _points[0].Values;
        foreach (var (pointDay, values) in _points)
        {
            if (pointDay > day) break;
            found = values;
        }
        return found;
    }

    /// <summary>The first day the item was in <paramref name="category"/>, or null.</summary>
    public DateOnly? FirstDayIn(StateCategory category) =>
        _points.Where(p => p.Values.Category == category).Select(p => (DateOnly?)p.Day).FirstOrDefault();

    /// <summary>The day of the last move into completed when the item is completed now, else null.</summary>
    public DateOnly? CompletedOn()
    {
        if (_points[^1].Values.Category != StateCategory.Completed) return null;
        var i = _points.Count - 1;
        while (i > 0 && _points[i - 1].Values.Category == StateCategory.Completed) i--;
        return _points[i].Day;
    }

    public static DateOnly DayOf(DateTimeOffset at, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);

    private static ItemDay Read(Dictionary<string, string?> values, IReadOnlyList<ItemType> types, ItemType? currentType)
    {
        var type = types.FirstOrDefault(t => string.Equals(t.Name, values["type"], StringComparison.OrdinalIgnoreCase)) ?? currentType;
        var state = type?.States.FirstOrDefault(s => string.Equals(s.Name, values["state"], StringComparison.OrdinalIgnoreCase));
        return new ItemDay(
            true, values["type"], state?.Category ?? StateCategory.Proposed, values["iteration"], values["release"],
            Parse(values["storyPoints"]), Parse(values["remainingWork"]), Parse(values["completedWork"]));
    }

    private static string? Number(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);

    private static decimal? Parse(string? text) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;
}
