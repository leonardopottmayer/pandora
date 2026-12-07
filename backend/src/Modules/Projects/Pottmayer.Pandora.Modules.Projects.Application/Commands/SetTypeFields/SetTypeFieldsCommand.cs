using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTypeFields;

/// <param name="DefaultValue">In the field's value shape; null (or empty) for none.</param>
public sealed record TypeFieldInput(Guid FieldId, bool IsRequired, JsonElement? DefaultValue);

public sealed record SetTypeFieldsInput(Guid UserId, string ProjectKey, Guid ItemTypeId, IReadOnlyList<TypeFieldInput> Fields);

/// <summary>
/// Replaces the custom fields on an item type, in form order. Items keep the values of fields taken off the type;
/// a new required field applies from the item's next save.
/// </summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class SetTypeFieldsCommand(SetTypeFieldsInput input) : CommandBase<SetTypeFieldsInput, IReadOnlyList<ItemTypeFieldDto>>(input);
