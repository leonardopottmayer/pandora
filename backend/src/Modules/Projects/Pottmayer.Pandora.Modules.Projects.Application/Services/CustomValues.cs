using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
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
    public static Task<Result<string>> ApplyAsync(
        IDataContext ctx, Guid projectId, ItemType type, IReadOnlyList<CustomField> fields, IReadOnlyList<ItemTypeField> typeFields,
        string? current, IReadOnlyDictionary<Guid, JsonElement>? input, CancellationToken ct)
    {
        // J2 contract stub: the custom fields agent replaces this body.
        return Task.FromResult(Result<string>.Success(current ?? "{}"));
    }
}
