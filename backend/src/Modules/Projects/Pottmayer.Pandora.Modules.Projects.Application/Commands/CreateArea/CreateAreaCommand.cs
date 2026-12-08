using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateArea;

/// <param name="ParentId">Null adds it at the top of the tree.</param>
public sealed record CreateAreaInput(Guid UserId, string Key, Guid? ParentId, string Name);

/// <summary>Appends an area to a node's children (or to the top).</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class CreateAreaCommand(CreateAreaInput input) : CommandBase<CreateAreaInput, AreaDto>(input);
