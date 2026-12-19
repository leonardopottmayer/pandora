using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteProject;

public sealed record DeleteProjectInput(Guid UserId, Guid ProjectId);

/// <summary>Deletes a project; its log entries stay, without the project.</summary>
[RequiresPermission(CareerPermissions.Projects.Delete)]
public sealed class DeleteProjectCommand(DeleteProjectInput input) : CommandBase<DeleteProjectInput, bool>(input);
