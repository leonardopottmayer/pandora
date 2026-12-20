using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UnfollowSource;

public sealed class UnfollowSourceCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<UnfollowSourceCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(UnfollowSourceCommand request, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var sources = ctx.AcquireRepository<ISourceRepository>();
            var source = await sources.FindForUserAsync(request.Input.SourceId, request.Input.UserId, token);
            if (source is null) return Result<bool>.Failure([RadarErrors.SourceNotFound]);
            await sources.RemoveAsync(source, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}
