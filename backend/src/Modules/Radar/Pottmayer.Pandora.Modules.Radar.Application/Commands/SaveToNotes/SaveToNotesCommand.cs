using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.SaveToNotes;

public sealed record SaveToNotesInput(Guid UserId, Guid RadarItemId);

/// <summary>The Notes page the item went to.</summary>
public sealed record SavedToNotesDto(Guid PageId, string Title);

/// <summary>
/// R5: puts an item (title, link, summary) in the user's Notes inbox through Notes' capture, and saves it in the radar.
/// Saving the same item twice reaches the same capture and does not write it again.
/// </summary>
[RequiresPermission(RadarPermissions.Items.Update)]
public sealed class SaveToNotesCommand(SaveToNotesInput input) : CommandBase<SaveToNotesInput, SavedToNotesDto>(input);
