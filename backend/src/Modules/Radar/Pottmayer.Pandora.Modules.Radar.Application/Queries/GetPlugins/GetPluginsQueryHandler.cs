using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Application.Queries.GetPlugins;

public sealed class GetPluginsQueryHandler(RadarPlugins plugins) : QueryHandlerBase<GetPluginsQuery, IReadOnlyList<PluginDto>>
{
    protected override Task<Result<IReadOnlyList<PluginDto>>> HandleAsync(GetPluginsQuery request, CancellationToken ct) =>
        Task.FromResult(Ok([.. plugins.All.Select(PluginDto.From)]));
}
