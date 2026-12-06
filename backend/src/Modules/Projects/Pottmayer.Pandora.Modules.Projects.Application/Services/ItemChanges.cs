using System.Globalization;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// What a revision records: the item's fields as readable text before and after a change (a state's name, a parent's
/// key, rich text as plain text), and the fields that differ.
/// </summary>
public static class ItemChanges
{
    public static IReadOnlyDictionary<string, string?> Snapshot(WorkItem item, IReadOnlyList<ItemType> types, string? parentKey)
    {
        var type = types.FirstOrDefault(t => t.Id == item.ItemTypeId);
        return new Dictionary<string, string?>
        {
            ["type"] = type?.Name,
            ["parent"] = parentKey,
            ["title"] = item.Title,
            ["state"] = type?.FindState(item.StateId)?.Name,
            ["description"] = Text(RichText.ToText(item.Description)),
            ["acceptanceCriteria"] = Text(RichText.ToText(item.AcceptanceCriteria)),
            ["priority"] = item.Priority?.ToString(CultureInfo.InvariantCulture),
            ["assignee"] = item.AssigneeId?.ToString(),
            ["storyPoints"] = Number(item.StoryPoints),
            ["originalWork"] = Number(item.OriginalWork),
            ["remainingWork"] = Number(item.RemainingWork),
            ["completedWork"] = Number(item.CompletedWork),
            ["startDate"] = item.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["dueDate"] = item.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["targetDate"] = item.TargetDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["tags"] = item.Tags.Length == 0 ? null : string.Join(", ", item.Tags),
        };
    }

    /// <summary>The fields whose value differs, in the snapshot's order. With no <paramref name="before"/>, every set field.</summary>
    public static IReadOnlyList<FieldChange> Diff(IReadOnlyDictionary<string, string?>? before, IReadOnlyDictionary<string, string?> after) =>
        [.. after.Where(pair => before is null ? pair.Value is not null : before.GetValueOrDefault(pair.Key) != pair.Value)
                 .Select(pair => new FieldChange(pair.Key, before?.GetValueOrDefault(pair.Key), pair.Value))];

    private static string? Text(string text) => text.Length == 0 ? null : text;

    private static string? Number(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);
}
