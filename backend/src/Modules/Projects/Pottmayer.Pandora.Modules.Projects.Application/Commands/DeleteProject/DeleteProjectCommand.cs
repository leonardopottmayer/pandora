using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteProject;

public sealed record DeleteProjectInput(Guid UserId, string Key);

/// <summary>Deletes a project with its process, items, comments, history and attachments.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Delete)]
public sealed class DeleteProjectCommand(DeleteProjectInput input) : CommandBase<DeleteProjectInput, bool>(input);
