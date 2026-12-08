using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddColumn;

public sealed record AddColumnInput(Guid UserId, string Key, Guid BoardId, Guid? ParentId, string Name, string? Color, int? WipLimit, string? DefinitionOfDone);

/// <summary>Appends a column to a column's children or to the top; a leaf parent hands its state mappings to it.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class AddColumnCommand(AddColumnInput input) : CommandBase<AddColumnInput, BoardDto>(input);
