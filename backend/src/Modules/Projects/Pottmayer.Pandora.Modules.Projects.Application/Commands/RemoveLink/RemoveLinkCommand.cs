using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.RemoveLink;

/// <param name="Kind">As on add: a stored kind, or blocked-by, duplicated-by, successor for a link from the other item.</param>
public sealed record RemoveLinkInput(Guid UserId, string ItemKey, string Kind, string TargetKey);

/// <summary>Removes a link of the item, with a history entry on the item.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class RemoveLinkCommand(RemoveLinkInput input) : CommandBase<RemoveLinkInput, bool>(input);
