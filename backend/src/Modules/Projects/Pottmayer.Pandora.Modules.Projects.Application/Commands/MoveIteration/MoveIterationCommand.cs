using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveIteration;

/// <param name="ParentId">The new parent; null moves it to the top.</param>
/// <param name="Position">0-based place among its new siblings.</param>
public sealed record MoveIterationInput(Guid UserId, string Key, Guid IterationId, Guid? ParentId, int Position);

/// <summary>Moves an iteration with its subtree under another node (never one of its own) and returns the tree.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class MoveIterationCommand(MoveIterationInput input) : CommandBase<MoveIterationInput, IReadOnlyList<IterationDto>>(input);
