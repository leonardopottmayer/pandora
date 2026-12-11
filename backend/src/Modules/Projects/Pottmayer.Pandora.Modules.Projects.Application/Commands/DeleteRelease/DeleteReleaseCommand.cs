using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteRelease;

public sealed record DeleteReleaseInput(Guid UserId, string Key, Guid ReleaseId);

/// <summary>Deletes a release; its items are left without one, each with a history entry.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteReleaseCommand(DeleteReleaseInput input) : CommandBase<DeleteReleaseInput, bool>(input);
