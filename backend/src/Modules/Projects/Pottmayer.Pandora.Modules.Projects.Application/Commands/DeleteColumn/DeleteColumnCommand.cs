using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteColumn;

public sealed record DeleteColumnInput(Guid UserId, string Key, Guid BoardId, Guid ColumnId);

/// <summary>Removes a column with its subtree; its cards fall back to the leaves mapped to their states.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteColumnCommand(DeleteColumnInput input) : CommandBase<DeleteColumnInput, BoardDto>(input);
