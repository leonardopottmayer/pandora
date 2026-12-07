using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderLanes;

public sealed record ReorderLanesInput(Guid UserId, string Key, Guid BoardId, IReadOnlyList<Guid> Ids);

/// <summary>Orders the board's lanes, top first.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class ReorderLanesCommand(ReorderLanesInput input) : CommandBase<ReorderLanesInput, BoardDto>(input);
