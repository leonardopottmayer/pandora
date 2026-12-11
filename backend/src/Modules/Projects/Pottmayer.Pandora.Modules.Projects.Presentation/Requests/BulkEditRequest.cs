using Pottmayer.Pandora.Modules.Projects.Application.Commands.BulkEditItems;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="ItemKeys">1 to 500 items of the project, such as PAN-12.</param>
/// <param name="Changes">What to set on every item; fields left out stay as each item has them.</param>
/// <param name="Clear">Fields to empty: assignee, iteration, area, release, parent, priority.</param>
public sealed record BulkEditRequest(IReadOnlyList<string>? ItemKeys, BulkChanges? Changes, IReadOnlyList<string>? Clear);
