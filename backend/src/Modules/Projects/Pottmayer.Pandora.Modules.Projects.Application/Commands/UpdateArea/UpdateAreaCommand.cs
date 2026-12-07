using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateArea;

public sealed record UpdateAreaInput(Guid UserId, string Key, Guid AreaId, string Name);

/// <summary>Renames an area; the items' history keeps the path they had.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class UpdateAreaCommand(UpdateAreaInput input) : CommandBase<UpdateAreaInput, AreaDto>(input);
