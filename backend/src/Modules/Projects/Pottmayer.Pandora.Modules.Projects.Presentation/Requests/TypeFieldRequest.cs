using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <summary>A custom field on an item type; the body of <c>PUT types/{typeId}/fields</c> is a list of these, in form order.</summary>
/// <param name="DefaultValue">The value a new item starts with, in the field's value shape; null for none.</param>
public sealed record TypeFieldRequest(Guid FieldId, bool IsRequired, JsonElement? DefaultValue);
