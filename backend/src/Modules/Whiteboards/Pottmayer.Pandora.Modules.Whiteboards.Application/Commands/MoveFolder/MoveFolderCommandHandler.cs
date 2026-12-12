using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveFolder;

public sealed class MoveFolderCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<MoveFolderCommand, FolderDto>
{
    protected override async Task<Result<FolderDto>> HandleAsync(MoveFolderCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var folders = ctx.AcquireRepository<IFolderRepository>();
            var all = await folders.ListForUserAsync(input.UserId, token);
            var folder = all.FirstOrDefault(f => f.Id == input.FolderId);
            if (folder is null || (input.ParentId is { } parent && all.All(f => f.Id != parent)))
                return Result<FolderDto>.Failure([BoardErrors.FolderNotFound]);
            if (folder.MoveTo(input.ParentId, all) is { } error) return Result<FolderDto>.Failure([error]);
            await folders.UpdateAsync(folder, token);
            return Result<FolderDto>.Success(FolderDto.From(folder));
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
