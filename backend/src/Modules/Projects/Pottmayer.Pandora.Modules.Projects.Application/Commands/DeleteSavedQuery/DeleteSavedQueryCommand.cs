using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteSavedQuery;

public sealed record DeleteSavedQueryInput(Guid UserId, string Key, Guid Id);

/// <summary>Deletes a saved query: its owner, or a project admin for a shared one.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class DeleteSavedQueryCommand(DeleteSavedQueryInput input) : CommandBase<DeleteSavedQueryInput, bool>(input);
