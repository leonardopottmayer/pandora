using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteArea;

public sealed record DeleteAreaInput(Guid UserId, string Key, Guid AreaId);

/// <summary>Deletes an area with its subtree; its items are left without an area, each with a history entry.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteAreaCommand(DeleteAreaInput input) : CommandBase<DeleteAreaInput, bool>(input);
