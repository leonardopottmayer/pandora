using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveColumn;

public sealed record MoveColumnInput(Guid UserId, string Key, Guid BoardId, Guid ColumnId, Guid? ParentId, int Position);

/// <summary>Moves a column, with its subtree, under another column or to the top, at a 0-based position among its new siblings.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class MoveColumnCommand(MoveColumnInput input) : CommandBase<MoveColumnInput, BoardDto>(input);
