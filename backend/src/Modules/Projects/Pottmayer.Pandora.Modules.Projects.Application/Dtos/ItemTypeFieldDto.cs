using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="DefaultValue">The value a new item starts with, in the field's value shape; null starts it empty.</param>
public sealed record ItemTypeFieldDto(Guid FieldId, bool IsRequired, JsonElement? DefaultValue, int Position)
{
    public static ItemTypeFieldDto From(ItemTypeField f) =>
        new(f.FieldId, f.IsRequired, f.DefaultValue is { } v ? JsonSerializer.Deserialize<JsonElement>(v) : null, f.Position);
}
