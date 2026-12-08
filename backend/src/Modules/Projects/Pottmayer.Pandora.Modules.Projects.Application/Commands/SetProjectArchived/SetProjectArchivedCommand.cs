using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SetProjectArchived;

public sealed record SetProjectArchivedInput(Guid UserId, string Key, bool Archived);

/// <summary>Archives a project (it leaves the list, nothing is lost) or brings it back.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class SetProjectArchivedCommand(SetProjectArchivedInput input) : CommandBase<SetProjectArchivedInput, ProjectDto>(input);
