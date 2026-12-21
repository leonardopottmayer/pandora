using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ImportYouTubeSubscriptions;

/// <param name="AccountId">A Google account of Integrations with the <c>youtube.readonly</c> scope.</param>
public sealed record ImportYouTubeSubscriptionsInput(Guid UserId, Guid RadarId, Guid AccountId, string Delivery = "digest", int IntervalMinutes = 60);

/// <summary>How many channels became sources, and how many the radar already followed.</summary>
public sealed record ImportResultDto(int Followed, int AlreadyFollowed);

/// <summary>R5: follows every YouTube channel the user subscribes to (Integrations OAuth) in a radar.</summary>
[RequiresPermission(RadarPermissions.Sources.Create)]
public sealed class ImportYouTubeSubscriptionsCommand(ImportYouTubeSubscriptionsInput input)
    : CommandBase<ImportYouTubeSubscriptionsInput, ImportResultDto>(input);
