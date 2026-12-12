using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoardVersion;

public sealed class RenameBoardVersionCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<RenameBoardVersionCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RenameBoardVersionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var name = BoardVersion.CleanName(input.Name);
        if (name is null && !string.IsNullOrWhiteSpace(input.Name)) return Fail([BoardErrors.InvalidVersionName]);

        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<bool>.Failure([BoardErrors.NotFound]);
            return await ctx.AcquireRepository<IBoardVersionRepository>().RenameAsync(board.Id, input.Number, name, token)
                ? Result<bool>.Success(true)
                : Result<bool>.Failure([BoardErrors.VersionNotFound]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}
