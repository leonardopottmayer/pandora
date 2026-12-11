using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.BulkEditItems;

/// <param name="ItemKeys">1 to 500 items of the project.</param>
/// <param name="Clear">Fields to empty: assignee, iteration, area, release, parent, priority.</param>
public sealed record BulkEditItemsInput(
    Guid UserId, string Key, IReadOnlyList<string> ItemKeys, BulkChanges Changes, IReadOnlyList<string>? Clear = null);

/// <summary>
/// Changes several items at once, all or nothing: every item passes the checks of a single update before any changes.
/// Each changed item gets a new version and one history entry; items that already have the values are skipped.
/// </summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class BulkEditItemsCommand(BulkEditItemsInput input) : CommandBase<BulkEditItemsInput, BulkEditResultDto>(input);
