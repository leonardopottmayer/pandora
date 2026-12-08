using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Type">text, long-text, number, decimal, date, date-time, boolean, single-select, multi-select, url or user.</param>
/// <param name="Config">The type's settings, such as the options of a select (<c>{ "options": [{ "id", "label", "color" }] }</c>).</param>
public sealed record CustomFieldDto(Guid Id, string Name, string Type, JsonElement Config, int Position)
{
    public static CustomFieldDto From(CustomField f) =>
        new(f.Id, f.Name, f.Type.Value, JsonSerializer.Deserialize<JsonElement>(f.Config), f.Position);
}
