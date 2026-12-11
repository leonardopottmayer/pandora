using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddState;

/// <param name="Category">proposed, in-progress, resolved, completed or removed.</param>
public sealed record AddStateInput(Guid UserId, string Key, Guid TypeId, string Name, string Color, string Category);

/// <summary>Adds a state at the end of an item type's workflow.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class AddStateCommand(AddStateInput input) : CommandBase<AddStateInput, ItemTypeDto>(input);
