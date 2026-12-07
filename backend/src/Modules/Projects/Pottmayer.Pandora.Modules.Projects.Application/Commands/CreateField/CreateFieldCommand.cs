using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateField;

public sealed record CreateFieldInput(Guid UserId, string ProjectKey, string Name, string Type, JsonElement Config);

/// <summary>Adds a custom field at the end of the project's fields. Its type never changes afterwards.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateFieldCommand(CreateFieldInput input) : CommandBase<CreateFieldInput, CustomFieldDto>(input);
