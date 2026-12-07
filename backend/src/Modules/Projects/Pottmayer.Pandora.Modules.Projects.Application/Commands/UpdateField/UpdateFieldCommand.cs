using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateField;

public sealed record UpdateFieldInput(Guid UserId, string ProjectKey, Guid FieldId, string Name, JsonElement Config);

/// <summary>
/// Renames a custom field or changes its settings. Values already stored stay as they are, even an option removed
/// from a select (history then shows its id).
/// </summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateFieldCommand(UpdateFieldInput input) : CommandBase<UpdateFieldInput, CustomFieldDto>(input);
