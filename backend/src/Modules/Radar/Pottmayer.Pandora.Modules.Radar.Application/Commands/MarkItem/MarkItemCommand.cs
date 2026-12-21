using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.MarkItem;

public sealed record MarkItemInput(Guid UserId, Guid RadarItemId, string? Feedback, bool ClearFeedback, bool? Saved, bool? Read);

/// <summary>Sets the feedback, saved or read mark of an item in a radar.</summary>
[RequiresPermission(RadarPermissions.Items.Update)]
public sealed class MarkItemCommand(MarkItemInput input) : CommandBase<MarkItemInput, FeedItemDto>(input);
