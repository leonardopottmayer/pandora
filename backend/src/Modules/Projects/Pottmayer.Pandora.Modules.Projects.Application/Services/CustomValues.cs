using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Fields;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>The custom field values of an item, checked against the fields on its type.</summary>
public static class CustomValues
{
    /// <summary>
    /// The item's <c>custom</c> document after applying <paramref name="input"/> (field id to value; a null value
    /// clears the field) over <paramref name="current"/>. A null <paramref name="current"/> is a new item, which starts
    /// from the type's defaults.
    /// </summary>
    public static async Task<Result<string>> ApplyAsync(
        IDataContext ctx, Guid projectId, ItemType type, IReadOnlyList<CustomField> fields, IReadOnlyList<ItemTypeField> typeFields,
        string? current, IReadOnlyDictionary<Guid, JsonElement>? input, CancellationToken ct)
    {
        var merged = Merge(type, fields, typeFields, current, input);
        if (merged.IsFailure) return Result<string>.Failure([.. merged.Errors]);
        var (document, users) = merged.Value;

        if (users.Count > 0)
        {
            var project = await ctx.AcquireRepository<IProjectRepository>().FindByIdAsync(projectId, ct);
            if (users.Any(id => project?.RoleOf(id) is null)) return Result<string>.Failure([ItemErrors.InvalidFieldValue]);
        }
        return Result<string>.Success(document);
    }

    /// <summary>
    /// The pure part of <see cref="ApplyAsync"/>: the merged document and the user ids it writes, which must be project
    /// members. Keys of fields no longer on the type (the item changed type) stay as they are.
    /// </summary>
    public static Result<(string Document, IReadOnlyList<Guid> Users)> Merge(
        ItemType type, IReadOnlyList<CustomField> fields, IReadOnlyList<ItemTypeField> typeFields,
        string? current, IReadOnlyDictionary<Guid, JsonElement>? input)
    {
        var onType = typeFields.Where(tf => tf.ItemTypeId == type.Id).ToList();
        var document = current is null ? new JsonObject() : JsonNode.Parse(current) as JsonObject ?? new JsonObject();
        var users = new List<Guid>();

        if (current is null)
            foreach (var tf in onType.Where(tf => tf.DefaultValue is not null && input?.ContainsKey(tf.FieldId) != true))
            {
                document[tf.FieldId.ToString()] = JsonNode.Parse(tf.DefaultValue!);
                if (fields.FirstOrDefault(f => f.Id == tf.FieldId)?.Type == FieldType.User) users.Add(Guid.Parse(tf.DefaultValue!.Trim('"')));
            }

        foreach (var (fieldId, value) in input ?? new Dictionary<Guid, JsonElement>())
        {
            var field = fields.FirstOrDefault(f => f.Id == fieldId);
            if (field is null || onType.All(tf => tf.FieldId != fieldId)) return Fail(ItemErrors.UnknownField);
            if (!FieldRules.TryNormalize(field, value, out var normalized)) return Fail(ItemErrors.InvalidFieldValue);

            if (normalized is null) document.Remove(fieldId.ToString());
            else document[fieldId.ToString()] = normalized;
            if (normalized is not null && field.Type == FieldType.User) users.Add(Guid.Parse(normalized.GetValue<string>()));
        }

        if (onType.Any(tf => tf.IsRequired && !document.ContainsKey(tf.FieldId.ToString()))) return Fail(ItemErrors.FieldRequired);
        return Result<(string, IReadOnlyList<Guid>)>.Success((document.ToJsonString(), users));
    }

    private static Result<(string, IReadOnlyList<Guid>)> Fail(Error error) => Result<(string, IReadOnlyList<Guid>)>.Failure([error]);
}
