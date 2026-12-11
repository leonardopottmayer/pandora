using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderLevels;

/// <param name="Ids">Every portfolio level, top first.</param>
public sealed record ReorderLevelsInput(Guid UserId, string Key, IReadOnlyList<Guid> Ids);

/// <summary>Orders the portfolio levels; the requirement and task levels stay at the bottom.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class ReorderLevelsCommand(ReorderLevelsInput input) : CommandBase<ReorderLevelsInput, IReadOnlyList<BacklogLevelDto>>(input);
