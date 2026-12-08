using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteState;

/// <param name="MoveTo">The state the items in the removed one move to; required when it has items.</param>
public sealed record DeleteStateInput(Guid UserId, string Key, Guid TypeId, Guid StateId, Guid? MoveTo);

/// <summary>Removes a state from a workflow; its items move to another state, each with a history entry.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteStateCommand(DeleteStateInput input) : CommandBase<DeleteStateInput, ItemTypeDto>(input);
