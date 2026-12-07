using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateState;

/// <param name="Category">proposed, in-progress, resolved, completed or removed.</param>
public sealed record UpdateStateInput(Guid UserId, string Key, Guid TypeId, Guid StateId, string Name, string Color, string Category);

/// <summary>Renames, recolors or recategorizes a workflow state.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateStateCommand(UpdateStateInput input) : CommandBase<UpdateStateInput, ItemTypeDto>(input);
