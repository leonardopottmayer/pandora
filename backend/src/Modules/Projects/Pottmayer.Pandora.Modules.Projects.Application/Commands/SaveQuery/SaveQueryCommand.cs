using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.SaveQuery;

public sealed record SaveQueryInput(Guid UserId, string Key, string Name, Query Query, bool IsShared);

/// <summary>Saves a query in the project for the caller, shared with the members or not; the query is checked first.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class SaveQueryCommand(SaveQueryInput input) : CommandBase<SaveQueryInput, SavedQueryDto>(input);
