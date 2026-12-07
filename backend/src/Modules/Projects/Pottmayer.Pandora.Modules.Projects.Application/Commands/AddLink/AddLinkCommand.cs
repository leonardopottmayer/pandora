using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLink;

/// <param name="Kind">related, blocks, duplicates or predecessor, read from the item; blocked-by, duplicated-by and successor store the link the other way.</param>
/// <param name="TargetKey">Another item of the same project, such as PAN-7.</param>
public sealed record AddLinkInput(Guid UserId, string ItemKey, string Kind, string TargetKey);

/// <summary>Links the item to another one, with a history entry on the item; returns the item's links.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class AddLinkCommand(AddLinkInput input) : CommandBase<AddLinkInput, IReadOnlyList<ItemLinkDto>>(input);
