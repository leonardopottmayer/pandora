using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteField;

public sealed record DeleteFieldInput(Guid UserId, string ProjectKey, Guid FieldId);

/// <summary>Deletes a custom field, its place on every type and its value on every item.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteFieldCommand(DeleteFieldInput input) : CommandBase<DeleteFieldInput, bool>(input);
