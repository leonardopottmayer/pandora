using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameFolder;

public sealed class RenameFolderCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<RenameFolderCommand, FolderDto>
{
    protected override async Task<Result<FolderDto>> HandleAsync(RenameFolderCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var folders = ctx.AcquireRepository<IFolderRepository>();
            var folder = await folders.GetByIdAsync(input.FolderId, token);
            if (folder is null || folder.UserId != input.UserId) return Result<FolderDto>.Failure([BoardErrors.FolderNotFound]);
            if (folder.Rename(input.Name) is { } error) return Result<FolderDto>.Failure([error]);
            await folders.UpdateAsync(folder, token);
            return Result<FolderDto>.Success(FolderDto.From(folder));
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
