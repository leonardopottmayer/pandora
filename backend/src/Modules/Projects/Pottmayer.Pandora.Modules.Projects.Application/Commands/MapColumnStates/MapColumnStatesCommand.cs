using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MapColumnStates;

public sealed record MapColumnStatesInput(Guid UserId, string Key, Guid BoardId, Guid ColumnId, IReadOnlyList<BoardStateRefDto> Mappings);

/// <summary>Replaces the states a leaf column maps, one per item type of the board's level.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class MapColumnStatesCommand(MapColumnStatesInput input) : CommandBase<MapColumnStatesInput, BoardDto>(input);
