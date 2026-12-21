using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ResolveSource;

public sealed class ResolveSourceCommandHandler(SourceResolver resolver) : CommandHandlerBase<ResolveSourceCommand, ResolvedSourceDto>
{
    protected override async Task<Result<ResolvedSourceDto>> HandleAsync(ResolveSourceCommand request, CancellationToken ct)
    {
        var resolved = await resolver.ResolveAsync(request.Input.Plugin, request.Input.Values, ct);
        return resolved.IsFailure ? Fail([.. resolved.Errors]) : Ok(resolved.Value!);
    }
}
