using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteBoard;

public sealed record DeleteBoardInput(Guid UserId, string Key, Guid BoardId);

/// <summary>Deletes an extra board; the default board of a level stays.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteBoardCommand(DeleteBoardInput input) : CommandBase<DeleteBoardInput, bool>(input);
