using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteFolder;

public sealed class DeleteFolderCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteFolderCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteFolderCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var folders = ctx.AcquireRepository<IFolderRepository>();
            var all = await folders.ListForUserAsync(input.UserId, token);
            var folder = all.FirstOrDefault(f => f.Id == input.FolderId);
            if (folder is null) return Result<bool>.Failure([BoardErrors.FolderNotFound]);
            foreach (var child in all.Where(f => f.ParentId == folder.Id))
            {
                child.ParentRemoved(folder.ParentId);
                await folders.UpdateAsync(child, token);
            }

            await ctx.AcquireRepository<IBoardRepository>().MoveAllAsync(input.UserId, folder.Id, folder.ParentId, token);
            await folders.RemoveAsync(folder, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
