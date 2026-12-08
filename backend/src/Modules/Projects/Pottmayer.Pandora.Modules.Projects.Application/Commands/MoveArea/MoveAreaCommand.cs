using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveArea;

/// <param name="ParentId">The new parent; null moves the area to the top.</param>
/// <param name="Position">0-based among the new siblings.</param>
public sealed record MoveAreaInput(Guid UserId, string Key, Guid AreaId, Guid? ParentId, int Position);

/// <summary>Moves an area with its subtree; returns the whole tree.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class MoveAreaCommand(MoveAreaInput input) : CommandBase<MoveAreaInput, IReadOnlyList<AreaDto>>(input);
