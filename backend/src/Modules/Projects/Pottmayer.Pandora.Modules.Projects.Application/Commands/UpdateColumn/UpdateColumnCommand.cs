using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateColumn;

public sealed record UpdateColumnInput(Guid UserId, string Key, Guid BoardId, Guid ColumnId, string Name, string? Color, int? WipLimit, string? DefinitionOfDone);

/// <summary>Sets a column's name, color, WIP limit and definition of done.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateColumnCommand(UpdateColumnInput input) : CommandBase<UpdateColumnInput, BoardDto>(input);
