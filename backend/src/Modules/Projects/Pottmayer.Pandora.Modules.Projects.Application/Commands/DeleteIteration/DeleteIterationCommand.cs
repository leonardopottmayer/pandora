using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteIteration;

public sealed record DeleteIterationInput(Guid UserId, string Key, Guid IterationId);

/// <summary>Deletes an iteration with its subtree; its items go back to the backlog, each with a history entry.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteIterationCommand(DeleteIterationInput input) : CommandBase<DeleteIterationInput, bool>(input);
