using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTransitions;

/// <param name="Transitions">The whole new set; empty lets any state go to any state.</param>
public sealed record SetTransitionsInput(Guid UserId, string Key, Guid TypeId, IReadOnlyList<TransitionSpec> Transitions);

/// <summary>Replaces the transitions of an item type's workflow and their reasons.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class SetTransitionsCommand(SetTransitionsInput input) : CommandBase<SetTransitionsInput, ItemTypeDto>(input);
