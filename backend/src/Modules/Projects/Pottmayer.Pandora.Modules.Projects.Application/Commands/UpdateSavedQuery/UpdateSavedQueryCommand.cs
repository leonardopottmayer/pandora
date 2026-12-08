using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateSavedQuery;

public sealed record UpdateSavedQueryInput(Guid UserId, string Key, Guid Id, string Name, Query Query, bool IsShared);

/// <summary>Renames, rewrites or (un)shares a saved query; only its owner may.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class UpdateSavedQueryCommand(UpdateSavedQueryInput input) : CommandBase<UpdateSavedQueryInput, SavedQueryDto>(input);
