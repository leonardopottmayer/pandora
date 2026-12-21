using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetPlugins;

public sealed record GetPluginsInput(Guid UserId);

/// <summary>The plugins with what they can do and their form fields.</summary>
[RequiresPermission(RadarPermissions.Sources.Read)]
public sealed class GetPluginsQuery(GetPluginsInput input) : QueryBase<GetPluginsInput, IReadOnlyList<PluginDto>>(input);
