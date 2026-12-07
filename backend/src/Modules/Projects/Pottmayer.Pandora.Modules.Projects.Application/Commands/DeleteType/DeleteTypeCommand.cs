using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteType;

public sealed record DeleteTypeInput(Guid UserId, string Key, Guid TypeId);

/// <summary>Removes an item type no item uses, and takes it out of the other types' allowed parents.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class DeleteTypeCommand(DeleteTypeInput input) : CommandBase<DeleteTypeInput, bool>(input);
