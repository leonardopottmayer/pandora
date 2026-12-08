using System.Globalization;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Fields;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// What a revision records: the item's fields as readable text before and after a change (a state's name, a parent's
/// key, an iteration's path, rich text as plain text), and the fields that differ. A custom field's key is <c>custom:{fieldId}</c>.
/// </summary>
public static class ItemChanges
{
    public static IReadOnlyDictionary<string, string?> Snapshot(
        WorkItem item, IReadOnlyList<ItemType> types, string? parentKey, IReadOnlyList<CustomField>? fields = null,
        string? iterationPath = null, string? areaPath = null, string? releaseName = null)
    {
        var type = types.FirstOrDefault(t => t.Id == item.ItemTypeId);
        var snapshot = new Dictionary<string, string?>
        {
            ["type"] = type?.Name,
            ["parent"] = parentKey,
            ["iteration"] = iterationPath,
            ["area"] = areaPath,
            ["release"] = releaseName,
            ["title"] = item.Title,
            ["state"] = type?.FindState(item.StateId)?.Name,
            ["reason"] = item.Reason,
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
        AddCustom(snapshot, item, fields ?? []);
        return snapshot;
    }

    /// <summary>Adds each custom value as readable text under <c>custom:{fieldId}</c>.</summary>
    private static void AddCustom(Dictionary<string, string?> snapshot, WorkItem item, IReadOnlyList<CustomField> fields)
    {
        // Every field gets a key, null when empty, so clearing a value shows up in the diff.
        using var document = JsonDocument.Parse(item.Custom);
        foreach (var field in fields)
            snapshot[$"custom:{field.Id}"] = document.RootElement.TryGetProperty(field.Id.ToString(), out var value)
                ? FieldRules.ToText(field, value)
                : null;
    }

    /// <summary>The fields whose value differs, in the snapshot's order. With no <paramref name="before"/>, every set field.</summary>
    public static IReadOnlyList<FieldChange> Diff(IReadOnlyDictionary<string, string?>? before, IReadOnlyDictionary<string, string?> after) =>
        [.. after.Where(pair => before is null ? pair.Value is not null : before.GetValueOrDefault(pair.Key) != pair.Value)
                 .Select(pair => new FieldChange(pair.Key, before?.GetValueOrDefault(pair.Key), pair.Value))];

    private static string? Text(string text) => text.Length == 0 ? null : text;

    private static string? Number(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);
}
